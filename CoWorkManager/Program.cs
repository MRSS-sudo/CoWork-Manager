using System.Globalization;
using CoWorkManager.Data;
using CoWorkManager.Design;
using CoWorkManager.Models;
using CoWorkManager.Services;

namespace CoWorkManager;

internal class Program
{
    private static AppDbContext     _db = null!;
    private static PlaceService     _placeService = null!;
    private static PlaceTypeService _placeTypeService = null!;
    private static UserService      _userService = null!;
    private static BookingService   _bookingService = null!;
    private static ReportService    _reportService = null!;

    private static bool _bookingFlowActive;
    private static bool _cancelFlowActive;
    private static bool _availabilityFlowActive;
    private static bool _bookingListFlowActive;
    private static bool _reportFlowActive;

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

        _placeService     = new PlaceService(_db);
        _placeTypeService = new PlaceTypeService(_db);
        _userService      = new UserService(_db);
        _bookingService   = new BookingService(_db);
        _reportService    = new ReportService(_db);

        while (true)
        {
            DrawMain();
            var choice = ConsoleDesign.ReadMenuChoice();

            try
            {
                switch (choice)
                {
                    case "1": await PlacesMenuAsync(); break;
                    case "2":
                        try
                        {
                            await AvailabilityFlowAsync();
                        }
                        catch (CancelledException)
                        {
                            ConsoleDesign.WarningMsg("Действие отменено.");
                            ConsoleDesign.Pause();
                        }
                        catch (OperationCanceledException) { return; }
                        catch (Exception ex)
                        {
                            _db.ChangeTracker.Clear();
                            ConsoleDesign.ErrorMsg(ex.Message);
                            ConsoleDesign.Pause();
                        }
                        break;
                    case "3":
                        try
                        {
                            await CreateBookingFlowAsync();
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
                        continue;
                    case "4":
                        try
                        {
                            await BookingListFlowAsync();
                        }
                        catch (CancelledException)
                        {
                            ConsoleDesign.WarningMsg("Действие отменено.");
                            ConsoleDesign.Pause();
                        }
                        catch (OperationCanceledException) { return; }
                        catch (Exception ex)
                        {
                            _db.ChangeTracker.Clear();
                            ConsoleDesign.ErrorMsg(ex.Message);
                            ConsoleDesign.Pause();
                        }
                        break;
                    case "5":
                        try
                        {
                            await CancelBookingFlowAsync();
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
                        break;
                    case "6": await ClientsMenuAsync(); break;
                    case "7":
                        try
                        {
                            await ReportsFlowAsync();
                        }
                        catch (CancelledException)
                        {
                            ConsoleDesign.WarningMsg("Действие отменено.");
                            ConsoleDesign.Pause();
                        }
                        catch (OperationCanceledException) { return; }
                        catch (Exception ex)
                        {
                            _db.ChangeTracker.Clear();
                            ConsoleDesign.ErrorMsg(ex.Message);
                            ConsoleDesign.Pause();
                        }
                        break;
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
            ("2", "Проверить доступность"),
            ("3", "Новое бронирование"),
            ("4", "Список бронирований"),
            ("5", "Отменить бронирование"),
            ("6", "Клиенты"),
            ("7", "Отчёты"),
            ("0", "Выход")
        );
    }

    private static Task ShowStubAsync(string name)
    {
        ConsoleDesign.InfoMsg($"Раздел «{name}» находится в разработке.");
        ConsoleDesign.Pause();
        return Task.CompletedTask;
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
                ("7", "Типы помещений"),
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
                    case "7": await PlaceTypesMenuAsync(); break;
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

    private static async Task ShowAllPlacesAsync()
    {
        var places = await _placeService.GetAllAsync();
        DrawPlacesTable(places);
    }

    private static void DrawPlacesTable(IReadOnlyList<ModelsPlace> places)
    {
        var headers = new[] { "ID", "Название", "Тип", "Мест", "Статус" };
        var aligns  = new[] { '^', '<', '<', '^', '<' };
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
        var places = await _placeService.GetAllAsync();
        if (places.Count == 0) { ConsoleDesign.WarningMsg("Помещений пока нет."); return null; }
        DrawPlacesTable(places);
        Console.WriteLine();

        var id = ConsoleDesign.PromptInt("ID помещения", 0, int.MaxValue);
        if (id == 0) throw new CancelledException();

        return places.FirstOrDefault(p => p.Id == id)
            ?? throw new InvalidOperationException($"Помещение с Id={id} не найдено.");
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

    // -------------------- Клиенты --------------------

    private static async Task ClientsMenuAsync()
    {
        while (true)
        {
            try { Console.Clear(); } catch { }
            ConsoleDesign.PrintLogo();
            ConsoleDesign.PrintMenuItems(
                ("1", "Показать всех клиентов"),
                ("2", "Добавить клиента"),
                ("3", "Удалить клиента"),
                ("0", "Назад")
            );

            var choice = ConsoleDesign.ReadMenuChoice();
            try
            {
                switch (choice)
                {
                    case "1": await ShowAllClientsAsync(); ConsoleDesign.Pause(); break;
                    case "2": await AddClientAsync(); ConsoleDesign.Pause(); break;
                    case "3": await DeleteClientAsync(); ConsoleDesign.Pause(); break;
                    case "0": return;
                    default: ConsoleDesign.ErrorMsg("Нет такого пункта меню."); ConsoleDesign.Pause(); break;
                }
            }
            catch (CancelledException)
            {
                ConsoleDesign.WarningMsg("Действие отменено.");
                ConsoleDesign.Pause();
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                ConsoleDesign.ErrorMsg(ex.Message);
                ConsoleDesign.Pause();
            }
        }
    }

    private static async Task ShowAllClientsAsync()
    {
        var users = await _userService.GetAllAsync();
        DrawClientsTable(users);
    }

    private static void DrawClientsTable(IReadOnlyList<ModelsUser> users)
    {
        var headers = new[] { "ID", "Имя", "Email", "Телефон", "Дата регистрации" };
        var aligns = new[] { '^', '<', '<', '<', '^' };
        var rows = users.Select(u => new[]
        {
            u.Id.ToString(),
            u.FullName,
            u.Email,
            u.Phone,
            u.CreatedAt.ToLocalTime().ToString("dd.MM.yyyy")
        }).ToArray();

        ConsoleDesign.PrintTable(headers, rows, aligns, "Клиенты (студенты/резиденты)");
    }

    private static async Task AddClientAsync()
    {
        ConsoleDesign.InfoMsg("Добавление нового клиента");
        Console.WriteLine();

        var fullName = ConsoleDesign.Prompt("ФИО");
        var email = ConsoleDesign.Prompt("Email");
        var phone = ConsoleDesign.Prompt("Телефон");

        var created = await _userService.AddAsync(fullName, email, phone);
        ConsoleDesign.SuccessMsg($"Клиент Id={created.Id} «{created.FullName}» зарегистрирован.");
    }

    private static async Task DeleteClientAsync()
    {
        var users = await _userService.GetAllAsync();
        if (users.Count == 0)
        {
            ConsoleDesign.WarningMsg("Клиентов пока нет.");
            return;
        }
        DrawClientsTable(users);
        Console.WriteLine();

        var id = ConsoleDesign.PromptInt("ID клиента для удаления", 1, int.MaxValue);
        var user = users.FirstOrDefault(u => u.Id == id)
            ?? throw new InvalidOperationException($"Клиент с Id={id} не найден.");

        ConsoleDesign.WarningMsg($"Будет удалён клиент: «{user.FullName}» (Id={user.Id}).");
        if (!ConsoleDesign.Confirm("Подтвердить?"))
        {
            ConsoleDesign.WarningMsg("Действие отменено.");
            return;
        }

        await _userService.DeleteAsync(id);
        ConsoleDesign.SuccessMsg("Клиент удалён.");
    }

    // -------------------- Бронирования --------------------

    private static async Task CreateBookingFlowAsync()
    {
        if (_bookingFlowActive)
        {
            ConsoleDesign.ErrorMsg("Форма бронирования уже открыта. Возврат в меню.");
            return;
        }

        _bookingFlowActive = true;
        try
        {
            try { Console.Clear(); } catch { }
            ConsoleDesign.PrintLogo();
            ConsoleDesign.InfoMsg("Новое бронирование");
            Console.WriteLine();

            // 1. Клиенты — сразу показываем список
            var users = await _userService.GetAllAsync();
            if (users.Count == 0)
            {
                ConsoleDesign.ErrorMsg("Нет зарегистрированных клиентов. Сначала добавьте клиента в разделе «Клиенты».");
                ConsoleDesign.Pause();
                return;
            }
            DrawClientsTable(users);
            Console.WriteLine();

            // 2. Дата
            var date = PromptDate("Дата бронирования", DateTime.Today);

            // 3. Время
            var startHour = ConsoleDesign.PromptInt(
                "Час начала", BookingService.OpenHour, BookingService.CloseHour - 1, 10);
            var endHour = ConsoleDesign.PromptInt(
                "Час окончания", startHour + 1, BookingService.CloseHour, startHour + 1);

            var start = date.Date.AddHours(startHour);
            var end = date.Date.AddHours(endHour);

            // 4. Валидация времени
            BookingService.ValidateTimeRange(start, end);

            // 5. Фильтр по вместимости
            Console.WriteLine();
            int? minCapacity = null;
            var capRaw = ConsoleDesign.PromptOptional("Мин. вместимость (Enter — без фильтра)");
            if (!string.IsNullOrWhiteSpace(capRaw))
            {
                if (!int.TryParse(capRaw, out var cap) || cap < 1 || cap > 1000)
                {
                    ConsoleDesign.ErrorMsg("Вместимость должна быть числом от 1 до 1000.");
                    ConsoleDesign.Pause();
                    return;
                }
                minCapacity = cap;
            }

            // 6. Доступные места
            var available = await _bookingService.GetAvailablePlacesAsync(start, end, minCapacity);
            if (available.Count == 0)
            {
                ConsoleDesign.ErrorMsg("На это время нет свободных мест. Попробуйте другое время или дату.");
                ConsoleDesign.Pause();
                return;
            }

            DrawAvailablePlacesTable(available, start, end);
            Console.WriteLine();

            // 7. Выбор места и клиента
            var placeId = ConsoleDesign.PromptInt("ID места", 1, int.MaxValue);
            var place = available.FirstOrDefault(p => p.Id == placeId)
                ?? throw new InvalidOperationException(
                    $"ID={placeId} отсутствует в списке свободных мест. Выберите ID из таблицы выше.");

            var userId = ConsoleDesign.PromptInt("ID клиента", 1, int.MaxValue);
            var user = users.FirstOrDefault(u => u.Id == userId)
                ?? throw new InvalidOperationException(
                    $"Клиент с Id={userId} не найден. Выберите ID из таблицы клиентов.");

            // 8. Сводка + подтверждение
            Console.WriteLine();
            Console.WriteLine("  " + ConsoleDesign.B("Сводка бронирования"));
            Console.WriteLine("  " + new string('─', 48));
            Console.WriteLine($"    {ConsoleDesign.B("Место:")}   {place.Name} ({place.Type.Name}, {place.Capacity} мест)");
            Console.WriteLine($"    {ConsoleDesign.B("Дата:")}    {start:dd.MM.yyyy}");
            Console.WriteLine($"    {ConsoleDesign.B("Время:")}   {startHour:00}:00–{endHour:00}:00");
            Console.WriteLine($"    {ConsoleDesign.B("Клиент:")}  {user.FullName} ({user.Phone})");
            Console.WriteLine();

            if (!ConsoleDesign.Confirm("Создать бронирование?"))
            {
                ConsoleDesign.WarningMsg("Действие отменено.");
                ConsoleDesign.Pause();
                return;
            }

            // 9. Повторная проверка + запись
            var booking = await _bookingService.CreateAsync(userId, placeId, start, end);
            ConsoleDesign.SuccessMsg($"Бронирование №{booking.Id} создано!");
            ConsoleDesign.Pause();
        }
        finally
        {
            _bookingFlowActive = false;
        }
    }

    private static void DrawAvailablePlacesTable(
    IReadOnlyList<ModelsPlace> places, DateTime start, DateTime end,
    string? customTitle = null)
    {
        var headers = new[] { "ID", "Название", "Тип", "Мест", "Доступность" };
        var aligns = new[] { '^', '<', '<', '^', '<' };
        var rows = places.Select(p => new[]
        {
        p.Id.ToString(),
        p.Name,
        p.Type.Name,
        p.Capacity.ToString(),
        ConsoleDesign.Color("Свободно", ConsoleDesign.Success)
    }).ToArray();

        var title = customTitle
            ?? $"Свободные места на {start:dd.MM.yyyy} {start:HH:mm}–{end:HH:mm}";
        ConsoleDesign.PrintTable(headers, rows, aligns, title);
    }

    // ---- Утилиты ввода даты ----

    private static DateTime PromptDate(string question, DateTime? def = null)
    {
        var defStr = def?.ToString("dd.MM.yyyy") ?? "сегодня";
        while (true)
        {
            var raw = ConsoleDesign.Prompt(question, defStr);
            if (TryParseDate(raw, out var d)) return d;
            ConsoleDesign.ErrorMsg("Не понимаю дату. Пример: 25.12.2026");
        }
    }

    private static bool TryParseDate(string input, out DateTime result)
    {
        result = default;
        var t = input.Trim().ToLowerInvariant();
        if (t is "сегодня" or "today") { result = DateTime.Today; return true; }
        if (t is "завтра" or "tomorrow") { result = DateTime.Today.AddDays(1); return true; }

        // dd.MM и d.M — без года, подставляем текущий
        var shortFormats = new[] { "dd.MM", "d.M" };
        foreach (var f in shortFormats)
        {
            if (DateTime.TryParseExact(t, f, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var p))
            {
                result = new DateTime(DateTime.Today.Year, p.Month, p.Day);
                return true;
            }
        }

        var fullFormats = new[] { "dd.MM.yyyy", "dd.MM.yy", "yyyy-MM-dd", "d.M.yyyy", "d.M.yy" };
        foreach (var f in fullFormats)
        {
            if (DateTime.TryParseExact(t, f, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var p))
            {
                result = p.Date;
                return true;
            }
        }
        return false;
    }

    // ================= Отмена бронирования =================

    private static async Task CancelBookingFlowAsync()
    {
        if (_cancelFlowActive)
        {
            ConsoleDesign.ErrorMsg("Форма отмены уже открыта. Возврат в меню.");
            return;
        }
        _cancelFlowActive = true;
        try
        {
            try { Console.Clear(); } catch { }
            ConsoleDesign.PrintLogo();
            ConsoleDesign.InfoMsg("Отмена бронирования");
            Console.WriteLine();

            // 1. Кто обратился — выбираем клиента
            var users = await _userService.GetAllAsync();
            if (users.Count == 0)
            {
                ConsoleDesign.ErrorMsg("Нет зарегистрированных клиентов.");
                ConsoleDesign.Pause();
                return;
            }
            DrawClientsTable(users);
            Console.WriteLine();

            var userId = ConsoleDesign.PromptInt("ID клиента", 1, int.MaxValue);
            var user = users.FirstOrDefault(u => u.Id == userId)
                ?? throw new InvalidOperationException(
                    $"Клиент с Id={userId} не найден. Выберите ID из таблицы выше.");

            // 2. Предстоящие активные брони этого клиента
            var bookings = await _bookingService.GetUpcomingForUserAsync(userId);
            if (bookings.Count == 0)
            {
                ConsoleDesign.WarningMsg(
                    $"У клиента «{user.FullName}» нет предстоящих активных броней.");
                ConsoleDesign.Pause();
                return;
            }

            DrawUpcomingBookingsTable(bookings, user.FullName);
            Console.WriteLine();

            // 3. ID брони
            var bookingId = ConsoleDesign.PromptInt("ID брони для отмены", 1, int.MaxValue);

            // 4. Проверка принадлежности: бронь может существовать, но быть чужой
            var target = await _bookingService.GetByIdAsync(bookingId);
            if (target is null)
            {
                ConsoleDesign.ErrorMsg($"Бронирование №{bookingId} не найдено.");
                ConsoleDesign.Pause();
                return;
            }
            if (target.UserId != userId)
            {
                ConsoleDesign.ErrorMsg(
                    $"Бронирование №{bookingId} принадлежит другому клиенту " +
                    $"«{target.User.FullName}». Отмена запрещена.");
                ConsoleDesign.Pause();
                return;
            }
            if (target.Status == BookingService.StatusCancelled)
            {
                ConsoleDesign.ErrorMsg($"Бронирование №{bookingId} уже отменено.");
                ConsoleDesign.Pause();
                return;
            }
            if (target.EndAt <= DateTime.Now)
            {
                ConsoleDesign.ErrorMsg($"Бронирование №{bookingId} уже завершено — отменить нельзя.");
                ConsoleDesign.Pause();
                return;
            }

            // 5. Сводка + подтверждение
            Console.WriteLine();
            Console.WriteLine("  " + ConsoleDesign.B("Отменяемая бронь"));
            Console.WriteLine("  " + new string('─', 48));
            Console.WriteLine($"    {ConsoleDesign.B("№:")}       {target.Id}");
            Console.WriteLine($"    {ConsoleDesign.B("Место:")}   {target.Place.Name} ({target.Place.Type.Name})");
            Console.WriteLine($"    {ConsoleDesign.B("Дата:")}    {target.StartAt:dd.MM.yyyy}");
            Console.WriteLine($"    {ConsoleDesign.B("Время:")}   {target.StartAt:HH:mm}–{target.EndAt:HH:mm}");
            Console.WriteLine($"    {ConsoleDesign.B("Клиент:")}  {target.User.FullName}");
            Console.WriteLine();

            if (!ConsoleDesign.Confirm("Отменить бронирование?"))
            {
                ConsoleDesign.WarningMsg("Действие отменено.");
                ConsoleDesign.Pause();
                return;
            }

            // 6. Отмена (в сервисе — повторная защита от гонок)
            var cancelled = await _bookingService.CancelAsync(bookingId, userId);
            ConsoleDesign.SuccessMsg(
                $"Бронирование №{cancelled.Id} отменено. Освободилось: " +
                $"{cancelled.Place.Name} ({cancelled.Place.Type.Name}) " +
                $"на {cancelled.StartAt:dd.MM.yyyy} {cancelled.StartAt:HH:mm}–{cancelled.EndAt:HH:mm}.");
            ConsoleDesign.Pause();
        }
        finally
        {
            _cancelFlowActive = false;
        }
    }

    private static void DrawUpcomingBookingsTable(
        IReadOnlyList<ModelsBooking> bookings, string userName)
    {
        var headers = new[] { "№", "Дата", "Время", "Место", "Статус" };
        var aligns = new[] { '^', '^', '^', '<', '<' };
        var rows = bookings.Select(b => new[]
        {
        b.Id.ToString(),
        b.StartAt.ToString("dd.MM.yyyy"),
        $"{b.StartAt:HH:mm}–{b.EndAt:HH:mm}",
        b.Place.Name,
        ConsoleDesign.Color("Активна", ConsoleDesign.Success)
    }).ToArray();

        ConsoleDesign.PrintTable(headers, rows, aligns,
            $"Предстоящие брони клиента «{userName}»");
    }

    // ================= Свободные места =================

    private static async Task AvailabilityFlowAsync()
    {
        if (_availabilityFlowActive)
        {
            ConsoleDesign.ErrorMsg("Форма проверки уже открыта. Возврат в меню.");
            return;
        }
        _availabilityFlowActive = true;
        try
        {
            try { Console.Clear(); } catch { }
            ConsoleDesign.PrintLogo();
            ConsoleDesign.InfoMsg("Проверка доступности");
            Console.WriteLine();

            var date = PromptDate("Дата", DateTime.Today);

            var startHour = ConsoleDesign.PromptInt(
                "Час начала", BookingService.OpenHour, BookingService.CloseHour - 1, 10);
            var endHour = ConsoleDesign.PromptInt(
                "Час окончания", startHour + 1, BookingService.CloseHour, startHour + 1);

            var start = date.Date.AddHours(startHour);
            var end = date.Date.AddHours(endHour);

            BookingService.ValidateTimeRange(start, end);

            Console.WriteLine();
            int? minCapacity = null;
            var capRaw = ConsoleDesign.PromptOptional("Мин. вместимость (Enter — без фильтра)");
            if (!string.IsNullOrWhiteSpace(capRaw))
            {
                if (!int.TryParse(capRaw, out var cap) || cap < 1 || cap > 1000)
                {
                    ConsoleDesign.ErrorMsg("Вместимость должна быть числом от 1 до 1000.");
                    ConsoleDesign.Pause();
                    return;
                }
                minCapacity = cap;
            }

            var available = await _bookingService.GetAvailablePlacesAsync(start, end, minCapacity);

            if (available.Count == 0)
            {
                await PrintNoAvailabilityAsync(start, end, minCapacity);
                ConsoleDesign.Pause();
                return;
            }

            var title = minCapacity is int c
                ? $"Свободные места на {start:dd.MM.yyyy} {startHour:00}:00–{endHour:00}:00 (вместимость ≥ {c})"
                : $"Свободные места на {start:dd.MM.yyyy} {startHour:00}:00–{endHour:00}:00";

            DrawAvailablePlacesTable(available, start, end, title);

            Console.WriteLine();
            ConsoleDesign.SuccessMsg($"Найдено свободных мест: {available.Count}.");
            if (minCapacity is int cap2)
            {
                var fitting = available.Count(p => p.Capacity >= cap2);
                ConsoleDesign.InfoMsg($"Из них подходят под требование ≥ {cap2} чел.: {fitting}.");
            }

            ConsoleDesign.Pause();
        }
        finally
        {
            _availabilityFlowActive = false;
        }
    }

    private static async Task PrintNoAvailabilityAsync(
        DateTime start, DateTime end, int? minCapacity)
    {
        if (minCapacity is int mc)
        {
            var all = await _bookingService.GetAvailablePlacesAsync(start, end, null);

            if (all.Count == 0)
            {
                ConsoleDesign.WarningMsg(
                    $"На {start:dd.MM.yyyy} {start:HH:mm}–{end:HH:mm} нет свободных мест.");
                ConsoleDesign.InfoMsg("Попробуйте другое время или другую дату.");
                return;
            }

            var maxCap = all.Max(p => p.Capacity);
            ConsoleDesign.WarningMsg(
                $"Нет свободных мест с вместимостью от {mc} чел. " +
                $"на {start:dd.MM.yyyy} {start:HH:mm}–{end:HH:mm}.");
            ConsoleDesign.InfoMsg(
                $"Максимальная вместимость среди свободных — {maxCap} чел. " +
                $"Снизьте требование или разделите группу между несколькими местами.");
        }
        else
        {
            ConsoleDesign.WarningMsg(
                $"На {start:dd.MM.yyyy} {start:HH:mm}–{end:HH:mm} нет свободных мест.");
            ConsoleDesign.InfoMsg("Попробуйте другое время или другую дату.");
        }
    }

    // ================= Список бронирования =================

    private static async Task BookingListFlowAsync()
    {
        if (_bookingListFlowActive)
        {
            ConsoleDesign.ErrorMsg("Форма уже открыта. Возврат в меню.");
            return;
        }
        _bookingListFlowActive = true;
        try
        {
            while (true)
            {
                try { Console.Clear(); } catch { }
                ConsoleDesign.PrintLogo();
                ConsoleDesign.InfoMsg("Список бронирований");
                Console.WriteLine();
                ConsoleDesign.PrintMenuItems(
                    ("1", "Все бронирования"),
                    ("2", "Брони конкретного клиента"),
                    ("0", "Назад")
                );

                var choice = ConsoleDesign.ReadMenuChoice();
                try
                {
                    switch (choice)
                    {
                        case "1": await ShowAllBookingsAsync(); break;
                        case "2": await ShowUserBookingsAsync(); break;
                        case "0": return;
                        default: ConsoleDesign.ErrorMsg("Нет такого пункта меню."); ConsoleDesign.Pause(); break;
                    }
                }
                catch (CancelledException)
                {
                    ConsoleDesign.WarningMsg("Действие отменено.");
                    ConsoleDesign.Pause();
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex)
                {
                    _db.ChangeTracker.Clear();
                    ConsoleDesign.ErrorMsg(ex.Message);
                    ConsoleDesign.Pause();
                }
            }
        }
        finally
        {
            _bookingListFlowActive = false;
        }
    }

    private static async Task ShowAllBookingsAsync()
    {
        var bookings = await _bookingService.GetAllAsync();

        try { Console.Clear(); } catch { }
        ConsoleDesign.PrintLogo();
        DrawBookingsTable(bookings, showClient: true, title: "Все бронирования");
        ConsoleDesign.Pause();
    }

    private static async Task ShowUserBookingsAsync()
    {
        try { Console.Clear(); } catch { }
        ConsoleDesign.PrintLogo();
        ConsoleDesign.InfoMsg("Брони конкретного клиента");
        Console.WriteLine();

        var users = await _userService.GetAllAsync();
        if (users.Count == 0)
        {
            ConsoleDesign.ErrorMsg("Нет зарегистрированных клиентов.");
            ConsoleDesign.Pause();
            return;
        }
        DrawClientsTable(users);
        Console.WriteLine();

        var userId = ConsoleDesign.PromptInt("ID клиента", 1, int.MaxValue);
        var user = users.FirstOrDefault(u => u.Id == userId)
            ?? throw new InvalidOperationException($"Клиент с Id={userId} не найден.");

        var all = await _bookingService.GetByUserAsync(userId);
        if (all.Count == 0)
        {
            ConsoleDesign.WarningMsg($"У клиента «{user.FullName}» пока нет бронирований.");
            ConsoleDesign.Pause();
            return;
        }

        var now = DateTime.Now;
        var upcoming = all
            .Where(b => b.Status == BookingService.StatusActive && b.EndAt > now)
            .OrderBy(b => b.StartAt)
            .ToList();
        var history = all
            .Where(b => !(b.Status == BookingService.StatusActive && b.EndAt > now))
            .OrderByDescending(b => b.StartAt)
            .ToList();

        try { Console.Clear(); } catch { }
        ConsoleDesign.PrintLogo();

        // --- Предстоящие ---
        if (upcoming.Count > 0)
        {
            DrawBookingsTable(upcoming, showClient: false,
                title: $"Предстоящие брони клиента «{user.FullName}»");
        }
        else
        {
            Console.WriteLine();
            Console.WriteLine("  " + ConsoleDesign.B($"Предстоящие брони клиента «{user.FullName}»"));
            ConsoleDesign.WarningMsg("Нет предстоящих броней.");
        }

        Console.WriteLine();

        // --- История ---
        if (history.Count > 0)
        {
            DrawBookingsTable(history, showClient: false,
                title: $"История броней клиента «{user.FullName}»");
        }
        else
        {
            Console.WriteLine();
            Console.WriteLine("  " + ConsoleDesign.B($"История броней клиента «{user.FullName}»"));
            ConsoleDesign.WarningMsg("История пуста.");
        }

        ConsoleDesign.Pause();
    }

    private static void DrawBookingsTable(
        IReadOnlyList<ModelsBooking> bookings, bool showClient, string title)
    {
        var now = DateTime.Now;

        string[] headers = showClient
            ? new[] { "№", "Дата", "Время", "Место", "Клиент", "Статус" }
            : new[] { "№", "Дата", "Время", "Место", "Статус" };
        char[] aligns = showClient
            ? new[] { '^', '^', '^', '<', '<', '<' }
            : new[] { '^', '^', '^', '<', '<' };

        var rows = bookings.Select(b =>
        {
            var (statusText, role) = GetBookingStatus(b, now);
            var statusColored = ConsoleDesign.Color(statusText, role);

            var baseRow = new List<string>
        {
            b.Id.ToString(),
            b.StartAt.ToString("dd.MM.yyyy"),
            $"{b.StartAt:HH:mm}–{b.EndAt:HH:mm}",
            b.Place.Name,
        };
            if (showClient) baseRow.Add(b.User.FullName);
            baseRow.Add(statusColored);
            return baseRow.ToArray();
        }).ToArray();

        ConsoleDesign.PrintTable(headers, rows, aligns, title);
    }

    private static (string text, string colorRole) GetBookingStatus(
        ModelsBooking b, DateTime now)
    {
        if (b.Status == BookingService.StatusCancelled)
            return ("Отменена", ConsoleDesign.Danger);
        if (b.EndAt <= now)
            return ("Завершена", ConsoleDesign.Muted);
        return ("Активна", ConsoleDesign.Success);
    }

    // ================= Отчёт =================

    private static async Task ReportsFlowAsync()
    {
        if (_reportFlowActive)
        {
            ConsoleDesign.ErrorMsg("Раздел «Отчёты» уже открыт. Возврат в меню.");
            return;
        }
        _reportFlowActive = true;
        try
        {
            while (true)
            {
                try { Console.Clear(); } catch { }
                ConsoleDesign.PrintLogo();
                ConsoleDesign.InfoMsg("Отчёты");
                Console.WriteLine();
                ConsoleDesign.PrintMenuItems(
                    ("1", "Сводка за период"),
                    ("2", "Популярность помещений"),
                    ("3", "Загрузка помещений"),
                    ("4", "Топ клиентов"),
                    ("0", "Назад")
                );

                var choice = ConsoleDesign.ReadMenuChoice();
                try
                {
                    switch (choice)
                    {
                        case "1": await ShowSummaryReportAsync(); break;
                        case "2": await ShowPopularityReportAsync(); break;
                        case "3": await ShowLoadReportAsync(); break;
                        case "4": await ShowTopClientsReportAsync(); break;
                        case "0": return;
                        default: ConsoleDesign.ErrorMsg("Нет такого пункта меню."); ConsoleDesign.Pause(); break;
                    }
                }
                catch (CancelledException)
                {
                    ConsoleDesign.WarningMsg("Действие отменено.");
                    ConsoleDesign.Pause();
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex)
                {
                    _db.ChangeTracker.Clear();
                    ConsoleDesign.ErrorMsg(ex.Message);
                    ConsoleDesign.Pause();
                }
            }
        }
        finally
        {
            _reportFlowActive = false;
        }
    }

    // ---------- Ввод периода (общий для всех отчётов) ----------
    private static (DateTime from, DateTime to) PromptPeriod()
    {
        var defFrom = DateTime.Today.AddDays(-30);
        var defTo = DateTime.Today;

        var from = PromptDate("Дата начала периода", defFrom);
        var to = PromptDate("Дата окончания периода", defTo);

        if (to < from)
            throw new InvalidOperationException(
                "Дата окончания не может быть раньше даты начала.");

        return (from, to);
    }

    private static void PrintPeriodHeader(DateTime from, DateTime to, string title)
    {
        try { Console.Clear(); } catch { }
        ConsoleDesign.PrintLogo();
        Console.WriteLine("  " + ConsoleDesign.B(title));
        Console.WriteLine("  " + ConsoleDesign.Muted +
            $"Период: {from:dd.MM.yyyy}–{to:dd.MM.yyyy} ({(to.Date - from.Date).Days + 1} дн.)" +
            ConsoleDesign.Reset);
    }

    // ---------- Отчёт 1: Сводка ----------
    private static async Task ShowSummaryReportAsync()
    {
        var (from, to) = PromptPeriod();
        var s = await _reportService.GetSummaryAsync(from, to);

        PrintPeriodHeader(from, to, "Сводка за период");

        if (s.TotalBookings == 0)
        {
            Console.WriteLine();
            ConsoleDesign.WarningMsg("За выбранный период броней не найдено.");
            ConsoleDesign.Pause();
            return;
        }

        Console.WriteLine();
        Console.WriteLine($"    {ConsoleDesign.B("Всего броней:")}         {s.TotalBookings}");
        Console.WriteLine($"    {ConsoleDesign.B("Активных:")}             {s.ActiveBookings}");
        Console.WriteLine($"    {ConsoleDesign.B("Отменено:")}             " +
            ConsoleDesign.Color($"{s.CancelledBookings} ({s.CancelRate * 100:F1}%)", ConsoleDesign.Danger));
        Console.WriteLine();
        Console.WriteLine($"    {ConsoleDesign.B("Уникальных клиентов:")}  {s.UniqueClients}");
        Console.WriteLine($"    {ConsoleDesign.B("Уникальных помещений:")} {s.UniquePlaces} из {s.ActivePlaces} активных");
        Console.WriteLine();
        Console.WriteLine($"    {ConsoleDesign.B("Забронировано часов:")}  {s.TotalHours:F1} ч");
        Console.WriteLine($"    {ConsoleDesign.B("Доступный фонд:")}       {s.AvailableHours:F0} ч " +
            ConsoleDesign.Muted + $"({(to.Date - from.Date).Days + 1} дн. × 14 ч × {s.ActivePlaces} мест)" +
            ConsoleDesign.Reset);
        Console.WriteLine($"    {ConsoleDesign.B("Общая загрузка:")}       " +
            $"{s.LoadRatio * 100:F1}%");
        Console.WriteLine();

        // полоса + легенда
        Console.WriteLine("    " + ConsoleDesign.ProgressBar(s.LoadRatio));
        Console.WriteLine();
        PrintLoadLegend();

        ConsoleDesign.Pause();
    }

    // ---------- Отчёт 2: Популярность помещений ----------
    private static async Task ShowPopularityReportAsync()
    {
        var (from, to) = PromptPeriod();
        var rows = await _reportService.GetPlacePopularityAsync(from, to);

        PrintPeriodHeader(from, to, "Популярность помещений");

        if (rows.Count == 0)
        {
            Console.WriteLine();
            ConsoleDesign.WarningMsg("За выбранный период активных броней не было.");
            ConsoleDesign.Pause();
            return;
        }

        var maxCount = rows.Max(r => r.BookingsCount);
        var headers = new[] { "ID", "Название", "Тип", "Броней", "Часов", "Относительно" };
        var aligns = new[] { '^', '<', '<', '^', '>', '<' };

        var table = rows.Select(r => new[]
        {
        r.PlaceId.ToString(),
        r.PlaceName,
        r.PlaceType,
        r.BookingsCount.ToString(),
        r.TotalHours.ToString("F1"),
        RelativeBar(maxCount > 0 ? (double)r.BookingsCount / maxCount : 0)
    }).ToArray();

        ConsoleDesign.PrintTable(headers, table, aligns);

        Console.WriteLine();
        ConsoleDesign.InfoMsg(
            $"Всего активных броней за период: {rows.Sum(r => r.BookingsCount)}; " +
            $"часов: {rows.Sum(r => r.TotalHours):F1}.");

        ConsoleDesign.Pause();
    }

    // ---------- Отчёт 3: Загрузка помещений ----------
    private static async Task ShowLoadReportAsync()
    {
        var (from, to) = PromptPeriod();
        var rows = await _reportService.GetPlaceLoadAsync(from, to);

        PrintPeriodHeader(from, to, "Загрузка помещений");

        if (rows.Count == 0)
        {
            Console.WriteLine();
            ConsoleDesign.WarningMsg("Активных помещений нет.");
            ConsoleDesign.Pause();
            return;
        }

        var headers = new[] { "ID", "Название", "Тип", "Часов", "Доступно", "Загрузка", "Процент" };
        var aligns = new[] { '^', '<', '<', '>', '>', '<', '>' };

        var table = rows.Select(r => new[]
        {
        r.PlaceId.ToString(),
        r.PlaceName,
        r.PlaceType,
        r.TotalHours.ToString("F1"),
        r.AvailableHours.ToString("F0"),
        ConsoleDesign.ProgressBar(r.Ratio),
        $"{r.Ratio * 100:F1}%"
    }).ToArray();

        ConsoleDesign.PrintTable(headers, table, aligns);

        // ИТОГО жирным
        var totalHours = rows.Sum(r => r.TotalHours);
        var totalAvail = rows.Sum(r => r.AvailableHours);
        var totalRatio = totalAvail > 0 ? totalHours / totalAvail : 0;

        Console.WriteLine();
        Console.WriteLine("    " +
            ConsoleDesign.B($"ИТОГО: {totalHours:F1} ч из {totalAvail:F0} доступных " +
            $"({totalRatio * 100:F1}%)"));

        Console.WriteLine();
        PrintLoadLegend();

        ConsoleDesign.Pause();
    }

    // ---------- Отчёт 4: Топ клиентов ----------
    private static async Task ShowTopClientsReportAsync()
    {
        var (from, to) = PromptPeriod();
        var rows = await _reportService.GetTopClientsAsync(from, to, top: 10);

        PrintPeriodHeader(from, to, "Топ клиентов");

        if (rows.Count == 0)
        {
            Console.WriteLine();
            ConsoleDesign.WarningMsg("За выбранный период активных броней не было.");
            ConsoleDesign.Pause();
            return;
        }

        var headers = new[] { "#", "Клиент", "Телефон", "Броней", "Часов" };
        var aligns = new[] { '^', '<', '<', '^', '>' };

        var table = rows
            .Select((r, i) => new[]
            {
            (i + 1).ToString(),
            r.FullName,
            r.Phone,
            r.BookingsCount.ToString(),
            r.TotalHours.ToString("F1")
            })
            .ToArray();

        ConsoleDesign.PrintTable(headers, table, aligns);

        ConsoleDesign.Pause();
    }

    // ---------- Вспомогательные ----------
    private static string RelativeBar(double ratio, string? color = null)
    {
        ratio = Math.Clamp(ratio, 0, 1);
        int filled = (int)Math.Round(ratio * 24);
        int empty = 24 - filled;
        color ??= ConsoleDesign.Info;
        return ConsoleDesign.Color(new string('█', filled), color)
             + ConsoleDesign.Muted + new string('░', empty) + ConsoleDesign.Reset;
    }

    private static void PrintLoadLegend()
    {
        Console.Write("  " + ConsoleDesign.Muted + "Легенда: " + ConsoleDesign.Reset);
        Console.Write(ConsoleDesign.Color("■", ConsoleDesign.Danger) + " <30%  ");
        Console.Write(ConsoleDesign.Color("■", ConsoleDesign.Warning) + " 30–60%  ");
        Console.WriteLine(ConsoleDesign.Color("■", ConsoleDesign.Success) + " >60%");
    }
}