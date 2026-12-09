using CoWorkManager.Data;
using CoWorkManager.Design;
using CoWorkManager.Models;
using CoWorkManager.Services;

namespace CoWorkManager;

internal class Program
{
    private static AppDbContext _db = null!;
    private static PlaceService _placeService = null!;
    private static PlaceTypeService _placeTypeService = null!;

    static async Task Main()
    {
        ConsoleDesign.Initialize();
        try { Console.Title = "COWORK MANAGER — бронирование"; } catch { }

        _db = new AppDbContext();
        try { await DbInitializer.InitializeAsync(_db); }
        catch (Exception ex)
        {
            ConsoleDesign.ErrorMsg($"Не удалось инициализировать БД: {ex.Message}");
            return;
        }

        _placeService = new PlaceService(_db);
        _placeTypeService = new PlaceTypeService(_db);

        while (true)
        {
            DrawMain();
            var choice = ConsoleDesign.ReadMenuChoice();
            try
            {
                switch (choice)
                {
                    case "1": await PlacesMenuAsync(); break;
                    case "2": await PlaceTypesMenuAsync(); break;
                    case "0": return;
                    default: ConsoleDesign.ErrorMsg("Нет такого пункта меню."); ConsoleDesign.Pause(); break;
                }
            }
            catch (OperationCanceledException) { return; }
        }
    }

    private static void ClearAndHeader()
    {
        try { Console.Clear(); } catch { }
        ConsoleDesign.PrintLogo();
        Console.WriteLine($"  Сегодня {DateTime.Now:dd.MM.yyyy}, работаем 8:00–22:00");
        Console.WriteLine();
    }

    private static void DrawMain()
    {
        ClearAndHeader();
        ConsoleDesign.PrintMenuItems(
            ("1", "Помещения и рабочие места"),
            ("2", "Типы помещений"),
            ("0", "Выход")
        );
    }

    // -------------------- Помещения --------------------
    private static async Task PlacesMenuAsync()
    {
        while (true)
        {
            try { Console.Clear(); } catch { }
            ConsoleDesign.PrintLogo();
            ConsoleDesign.PrintMenuItems(
                ("1", "Показать все помещения"),
                ("2", "Добавить помещение"),
                ("3", "Переименовать помещение"),
                ("4", "Изменить вместимость"),
                ("5", "Изменить тип помещения"),
                ("6", "Удалить помещение"),
                ("0", "Назад")
            );

            var choice = ConsoleDesign.ReadMenuChoice();

            try
            {
                switch (choice)
                {
                    case "1": await ShowAllPlacesAsync(); ConsoleDesign.Pause(); break;
                    case "2": await AddPlaceAsync(); ConsoleDesign.Pause(); break;
                    case "3": await RenamePlaceAsync(); ConsoleDesign.Pause(); break;
                    case "4": await ChangeCapacityAsync(); ConsoleDesign.Pause(); break;
                    case "5": await ChangePlaceTypeAsync(); ConsoleDesign.Pause(); break;
                    case "6": await DeletePlaceAsync(); ConsoleDesign.Pause(); break;
                    case "0": return;
                    default: ConsoleDesign.ErrorMsg("Нет такого пункта меню."); ConsoleDesign.Pause(); break;
                }
            }
            catch (CancelledException)
            {
                ConsoleDesign.WarningMsg("Действие отменено.");
                ConsoleDesign.Pause();
            }
            catch (OperationCanceledException) { return; }
            catch (Exception ex)
            {
                ConsoleDesign.ErrorMsg(ex.Message);
                ConsoleDesign.Pause();
            }
        }
    }

    private static async Task<List<ModelsPlace>> FetchPlacesAsync()
        => await _placeService.GetAllAsync();

    private static async Task ShowAllPlacesAsync()
    {
        var places = await FetchPlacesAsync();
        DrawPlacesTable(places);
    }

    private static void DrawPlacesTable(IReadOnlyList<ModelsPlace> places)
    {
        var headers = new[] { "ID", "Название", "Тип", "Мест", "Статус" };
        var aligns = new[] { '^', '<', '<', '^', '<' };
        var rows = places.Select(p =>
        {
            var status = p.IsActive
                ? ConsoleDesign.Color("Активно", ConsoleDesign.Success)
                : ConsoleDesign.Color("Неактивно", ConsoleDesign.Muted);
            return new[] { p.Id.ToString(), p.Name, p.Type.Name, p.Capacity.ToString(), status };
        }).ToArray();

        ConsoleDesign.PrintTable(headers, rows, aligns, "Помещения и рабочие места");
    }

    private static async Task<ModelsPlace?> PickPlaceAsync()
    {
        var places = await FetchPlacesAsync();
        if (places.Count == 0)
        {
            ConsoleDesign.WarningMsg("помещений пока нет.");
            return null;
        }

        DrawPlacesTable(places);
        Console.WriteLine();

        var id = ConsoleDesign.PromptInt("ID помещения", 0, int.MaxValue);
        if (id == 0) throw new CancelledException();

        var place = places.FirstOrDefault(p => p.Id == id)
            ?? throw new InvalidOperationException($"Помещение с Id={id} не найдено.");
        return place;
    }

    private static async Task AddPlaceAsync()
    {
        ConsoleDesign.InfoMsg("Добавление нового помещения");
        Console.WriteLine();

        var types = await _placeTypeService.GetAllAsync();
        if (types.Count == 0)
        {
            Console.WriteLine("Сначала создайте хотя бы один тип помещения.");
            return;
        }

        DrawTypesTable(types);
        Console.WriteLine();

        var name = ConsoleDesign.Prompt("Название помещения");
        var typeId = ConsoleDesign.PromptInt("ID типа", 1, int.MaxValue);
        var capacity = ConsoleDesign.PromptInt("Макс. вместимость", 1, 1000);

        var created = await _placeService.AddAsync(name, typeId, capacity);
        ConsoleDesign.SuccessMsg($"Помещение Id={created.Id} «{created.Name}» добавлено ({created.Type.Name}, {created.Capacity} мест).");
    }

    private static async Task RenamePlaceAsync()
    {
        ConsoleDesign.InfoMsg("Переименование помещения");
        var place = await PickPlaceAsync();
        if (place is null) return;

        ConsoleDesign.InfoMsg($"Текущее название: «{place.Name}»");
        var newName = ConsoleDesign.Prompt("Новое название");
        await _placeService.RenameAsync(place.Id, newName);
        ConsoleDesign.SuccessMsg($"Помещение Id={place.Id} переименовано в «{newName}».");
    }

    private static async Task ChangeCapacityAsync()
    {
        ConsoleDesign.InfoMsg("Изменение вместимости");
        var place = await PickPlaceAsync();
        if (place is null) return;

        ConsoleDesign.InfoMsg($"Текущая вместимость: {place.Capacity}");
        var capacity = ConsoleDesign.PromptInt("Новая вместимость", 1, 1000);
        await _placeService.ChangeCapacityAsync(place.Id, capacity);
        ConsoleDesign.SuccessMsg($"Вместимость «{place.Name}» = {capacity}.");
    }

    private static async Task ChangePlaceTypeAsync()
    {
        ConsoleDesign.InfoMsg("Изменение типа помещения");
        var place = await PickPlaceAsync();
        if (place is null) return;

        var types = await _placeTypeService.GetAllAsync();
        DrawTypesTable(types);
        Console.WriteLine();
        ConsoleDesign.InfoMsg($"Текущий тип: «{place.Type.Name}»");

        var newTypeId = ConsoleDesign.PromptInt("ID нового типа", 1, int.MaxValue);
        var updated = await _placeService.ChangeTypeAsync(place.Id, newTypeId);
        ConsoleDesign.SuccessMsg($"Тип помещения «{updated.Name}» теперь «{updated.Type.Name}».");
    }

    private static async Task DeletePlaceAsync()
    {
        ConsoleDesign.InfoMsg("Удаление помещения");
        var place = await PickPlaceAsync();
        if (place is null) return;

        ConsoleDesign.WarningMsg($"Будет удалено помещение: «{place.Name}» (Id={place.Id}).");
        if (!ConsoleDesign.Confirm("Подтвердить?"))
        {
            ConsoleDesign.WarningMsg("Действие отменено.");
            return;
        }

        var result = await _placeService.DeleteAsync(place.Id);
        if (result == DeletePlaceResult.SoftDeactivated)
            ConsoleDesign.WarningMsg("У помещения есть брони — переведено в статус «неактивно».");
        else
            ConsoleDesign.SuccessMsg("Помещение удалено.");
    }

    // -------------------- Типы помещений --------------------
    private static async Task PlaceTypesMenuAsync()
    {
        while (true)
        {
            try { Console.Clear(); } catch { }
            ConsoleDesign.PrintLogo();
            ConsoleDesign.PrintMenuItems(
                ("1", "Показать все типы"),
                ("2", "Добавить тип"),
                ("3", "Удалить тип"),
                ("0", "Назад")
            );

            var choice = ConsoleDesign.ReadMenuChoice();
            try
            {
                switch (choice)
                {
                    case "1": await ShowTypesAsync(); ConsoleDesign.Pause(); break;
                    case "2": await AddTypeAsync(); ConsoleDesign.Pause(); break;
                    case "3": await DeleteTypeAsync(); ConsoleDesign.Pause(); break;
                    case "0": return;
                    default: ConsoleDesign.ErrorMsg("Нет такого пункта меню."); ConsoleDesign.Pause(); break;
                }
            }
            catch (CancelledException)
            {
                ConsoleDesign.WarningMsg("Действие отменено.");
                ConsoleDesign.Pause();
            }
            catch (OperationCanceledException) { return; }
            catch (Exception ex)
            {
                ConsoleDesign.ErrorMsg(ex.Message);
                ConsoleDesign.Pause();
            }
        }
    }

    private static void DrawTypesTable(IReadOnlyList<ModelsPlaceType> types)
    {
        var rows = types.Select(t => new[] { t.Id.ToString(), t.Name }).ToArray();
        ConsoleDesign.PrintTable(
            new[] { "ID", "Название" },
            rows,
            new[] { '^', '<' },
            "Типы помещений"
        );
    }

    private static async Task ShowTypesAsync()
    {
        var types = await _placeTypeService.GetAllAsync();
        DrawTypesTable(types);
    }

    private static async Task AddTypeAsync()
    {
        var name = ConsoleDesign.Prompt("Название нового типа", null);
        var created = await _placeTypeService.AddAsync(name);
        ConsoleDesign.SuccessMsg($"Тип Id={created.Id} «{created.Name}» добавлен.");
    }

    private static async Task DeleteTypeAsync()
    {
        var types = await _placeTypeService.GetAllAsync();
        if (types.Count == 0)
        {
            ConsoleDesign.WarningMsg("Типов пока нет.");
            return;
        }
        DrawTypesTable(types);
        Console.WriteLine();

        var id = ConsoleDesign.PromptInt("ID типа для удаления", 1, int.MaxValue);
        if (!ConsoleDesign.Confirm("Подтвердить удаление?"))
        {
            ConsoleDesign.WarningMsg("Действие отменено.");
            return;
        }

        await _placeTypeService.DeleteAsync(id);
        ConsoleDesign.SuccessMsg("Тип удалён.");
    }
}