using CoWorkManager.Data;
using CoWorkManager.Helpers;
using CoWorkManager.Models;
using CoWorkManager.Services;

namespace CoWorkManager;

internal class Program
{
    // Epic 1
    private static AppDbContext _db = null;
    private static PlaceService _placeService = null;
    private static PlaceTypeService _placeTypeService = null;

    static async Task Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        _db = new AppDbContext();
        try
        {
            await DbInitializer.InitializeAsync(_db);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Не удалось инициализировать БД: {ex.Message}");
            return;
        }

        _placeService = new PlaceService(_db);
        _placeTypeService = new PlaceTypeService(_db);

        while (true)
        {
            ConsoleHelper.PrintHeader("CoWork Manager — Управление помещениями");
            Console.WriteLine("1. Помещения");
            Console.WriteLine("2. Типы помещений");
            Console.WriteLine("0. Выход");
            var choice = ConsoleHelper.ReadInt("Выбор: ", 0, 2);

            try
            {
                switch (choice)
                {
                    case 1: await PlacesMenuAsync(); break;
                    case 2: await PlaceTypesMenuAsync(); break;
                    case 0: return;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  ! Ошибка: {ex.Message}");
            }
        }
    }

    // -------------------- Places -------------------- (Epic 1)
    private static async Task PlacesMenuAsync()
    {
        while (true)
        {
            ConsoleHelper.PrintHeader("Помещения");
            Console.WriteLine("1. Показать все");
            Console.WriteLine("2. Добавить");
            Console.WriteLine("3. Переименовать");
            Console.WriteLine("4. Изменить вместимость");
            Console.WriteLine("5. Изменить тип");
            Console.WriteLine("6. Удалить");
            Console.WriteLine("0. Назад");
            var choice = ConsoleHelper.ReadInt("Выбор: ", 0, 6);

            try
            {
                switch (choice)
                {
                    case 1: await PrintPlacesAsync(); break;
                    case 2: await AddPlaceAsync(); break;
                    case 3: await RenamePlaceAsync(); break;
                    case 4: await ChangeCapacityAsync(); break;
                    case 5: await ChangePlaceTypeAsync(); break;
                    case 6: await DeletePlaceAsync(); break;
                    case 0: return;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  ! {ex.Message}");
            }
        }
    }

    private static async Task PrintPlacesAsync()
    {
        var places = await _placeService.GetAllAsync();
        PrintPlacesTable(places);
    }

    private static void PrintPlacesTable(IReadOnlyList<ModelsPlace> places)
    {
        if (places.Count == 0)
        {
            Console.WriteLine("  Помещений пока нет.");
            return;
        }

        Console.WriteLine();
        Console.WriteLine($"  {"ID",-4} {"Название",-32} {"Тип",-18} {"Вмест.",6}  {"Статус",-10}");
        Console.WriteLine("  " + new string('-', 78));
        foreach (var p in places)
        {
            var name = p.Name.Length > 32 ? p.Name[..29] + "..." : p.Name;
            var type = p.Type.Name.Length > 18 ? p.Type.Name[..15] + "..." : p.Type.Name;
            var status = p.IsActive ? "активно" : "неактивно";
            Console.WriteLine($"  {p.Id,-4} {name,-32} {type,-18} {p.Capacity,6}  {status,-10}");
        }
        Console.WriteLine();
    }

    private static async Task AddPlaceAsync()
    {
        ConsoleHelper.PrintHeader("Добавление помещения");

        var types = await _placeTypeService.GetAllAsync();
        if (types.Count == 0)
        {
            Console.WriteLine("  Сначала создайте хотя бы один тип помещения.");
            return;
        }

        Console.WriteLine("  Доступные типы:");
        foreach (var t in types)
            Console.WriteLine($"    {t.Id}. {t.Name}");

        var name = ConsoleHelper.ReadNonEmptyString("Название: ", 200);
        var typeId = ConsoleHelper.ReadInt("ID типа: ", int.MinValue, int.MaxValue);
        var capacity = ConsoleHelper.ReadInt("Макс. вместимость: ", 1, 1000);

        var created = await _placeService.AddAsync(name, typeId, capacity);
        Console.WriteLine($"  ✓ Добавлено помещение Id={created.Id}: «{created.Name}» ({created.Type.Name}, {created.Capacity} мест).");
    }

    private static async Task<ModelsPlace?> PickPlaceAsync()
    {
        var places = await _placeService.GetAllAsync();
        PrintPlacesTable(places);
        if (places.Count == 0) return null;

        var id = ConsoleHelper.ReadInt("ID помещения (0 — отмена): ", 0, int.MaxValue);
        if (id == 0) return null;

        var place = places.FirstOrDefault(p => p.Id == id);
        if (place is null) Console.WriteLine($"  ! Помещение с Id={id} не найдено.");
        return place;
    }

    private static async Task RenamePlaceAsync()
    {
        ConsoleHelper.PrintHeader("Переименование помещения");
        var place = await PickPlaceAsync();
        if (place is null) return;

        Console.WriteLine($"  Текущее название: «{place.Name}»");
        var newName = ConsoleHelper.ReadNonEmptyString("Новое название: ", 200);

        await _placeService.RenameAsync(place.Id, newName);
        Console.WriteLine($"  ✓ Помещение Id={place.Id} переименовано в «{newName.Trim()}».");
    }

    private static async Task ChangeCapacityAsync()
    {
        ConsoleHelper.PrintHeader("Изменение вместимости");
        var place = await PickPlaceAsync();
        if (place is null) return;

        Console.WriteLine($"  Текущая вместимость: {place.Capacity}");
        var capacity = ConsoleHelper.ReadInt("Новая вместимость: ", 1, 1000);

        await _placeService.ChangeCapacityAsync(place.Id, capacity);
        Console.WriteLine($"  ✓ Вместимость помещения «{place.Name}» = {capacity}.");
    }

    private static async Task ChangePlaceTypeAsync()
    {
        ConsoleHelper.PrintHeader("Изменение типа помещения");
        var place = await PickPlaceAsync();
        if (place is null) return;

        var types = await _placeTypeService.GetAllAsync();
        Console.WriteLine($"  Текущий тип: «{place.Type.Name}»");
        Console.WriteLine("  Доступные типы:");
        foreach (var t in types)
            Console.WriteLine($"    {t.Id}. {t.Name}");

        var newTypeId = ConsoleHelper.ReadInt("ID нового типа: ", int.MinValue, int.MaxValue);
        var updated = await _placeService.ChangeTypeAsync(place.Id, newTypeId);
        Console.WriteLine($"  ✓ Тип помещения «{updated.Name}» теперь «{updated.Type.Name}».");
    }

    private static async Task DeletePlaceAsync()
    {
        ConsoleHelper.PrintHeader("Удаление помещения");
        var place = await PickPlaceAsync();
        if (place is null) return;

        Console.WriteLine($"  Будет удалено помещение: «{place.Name}» (Id={place.Id}).");
        if (!ConsoleHelper.ReadConfirmation("Подтвердить?"))
        {
            Console.WriteLine("  Отменено.");
            return;
        }

        var result = await _placeService.DeleteAsync(place.Id);
        if (result == DeletePlaceResult.SoftDeactivated)
            Console.WriteLine("  ! У помещения есть связанные бронирования — оно переведено в статус «неактивно» (мягкое удаление).");
        else
            Console.WriteLine("  ✓ Помещение удалено.");
    }

    // -------------------- Place types -------------------- (Epic 1)
    private static async Task PlaceTypesMenuAsync()
    {
        while (true)
        {
            ConsoleHelper.PrintHeader("Типы помещений");
            Console.WriteLine("1. Показать все");
            Console.WriteLine("2. Добавить");
            Console.WriteLine("3. Удалить");
            Console.WriteLine("0. Назад");
            var choice = ConsoleHelper.ReadInt("Выбор: ", 0, 3);
            try
            {
                switch (choice)
                {
                    case 1: await PrintTypesAsync(); break;
                    case 2: await AddTypeAsync(); break;
                    case 3: await DeleteTypeAsync(); break;
                    case 0: return;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  ! {ex.Message}");
            }
        }
    }

    private static async Task PrintTypesAsync()
    {
        var types = await _placeTypeService.GetAllAsync();
        if (types.Count == 0)
        {
            Console.WriteLine("  Типов пока нет.");
            return;
        }
        Console.WriteLine();
        Console.WriteLine($"  {"ID",-4} {"Название",-30}");
        Console.WriteLine("  " + new string('-', 40));
        foreach (var t in types)
            Console.WriteLine($"  {t.Id,-4} {t.Name,-30}");
        Console.WriteLine();
    }

    private static async Task AddTypeAsync()
    {
        var name = ConsoleHelper.ReadNonEmptyString("Название нового типа: ", 100);
        var created = await _placeTypeService.AddAsync(name);
        Console.WriteLine($"  ✓ Тип Id={created.Id} «{created.Name}» добавлен.");
    }

    private static async Task DeleteTypeAsync()
    {
        await PrintTypesAsync();
        var id = ConsoleHelper.ReadInt("ID типа для удаления (0 — отмена): ", 0, int.MaxValue);
        if (id == 0) return;
        if (!ConsoleHelper.ReadConfirmation("Подтвердить удаление?")) return;

        await _placeTypeService.DeleteAsync(id);
        Console.WriteLine("  ✓ Тип удалён.");
    }
}