using CoWorkManager.Data;
using CoWorkManager.Models;
using Microsoft.EntityFrameworkCore;

namespace CoWorkManager.Services;

public class BookingService
{
    public const int OpenHour = 8;
    public const int CloseHour = 22;
    public const string StatusActive = "Active";
    public const string StatusCancelled = "Cancelled";

    private readonly AppDbContext _db;
    public BookingService(AppDbContext db) => _db = db;

    /// Свободные (активные) места на интервал [start, end) с опциональным фильтром по вместимости.
    public async Task<List<ModelsPlace>> GetAvailablePlacesAsync(
        DateTime start, DateTime end, int? minCapacity)
    {
        var query = _db.Places.AsNoTracking()
            .Include(p => p.Type)
            .Where(p => p.IsActive);

        if (minCapacity is int cap)
            query = query.Where(p => p.Capacity >= cap);

        var places = await query.ToListAsync();

        var busyIds = await _db.Bookings.AsNoTracking()
            .Where(b => b.Status != StatusCancelled
                        && b.StartAt < end && b.EndAt > start)
            .Select(b => b.PlaceId)
            .Distinct()
            .ToListAsync();

        return places
            .Where(p => !busyIds.Contains(p.Id))
            .OrderBy(p => p.Type.Name == "Переговорная" ? 0 : 1)
            .ThenBy(p => p.Id)
            .ToList();
    }

    /// Проверка времени вне зависимости от БД.
    public static void ValidateTimeRange(DateTime start, DateTime end)
    {
        if (start.Minute != 0 || start.Second != 0 || start.Millisecond != 0)
            throw new ArgumentException("Начало должно быть целым часом.");
        if (end.Minute != 0 || end.Second != 0 || end.Millisecond != 0)
            throw new ArgumentException("Окончание должно быть целым часом.");
        if (end <= start)
            throw new ArgumentException("Время окончания должно быть строго больше времени начала.");
        if (start.Hour < OpenHour || start.Hour > CloseHour - 1)
            throw new ArgumentException($"Начало должно быть между {OpenHour:00}:00 и {CloseHour - 1:00}:00.");
        if (end.Hour < OpenHour + 1 || end.Hour > CloseHour)
            throw new ArgumentException($"Окончание должно быть между {OpenHour + 1:00}:00 и {CloseHour:00}:00.");
        if (start.Date < DateTime.Today)
            throw new ArgumentException("Нельзя забронировать на прошедшую дату.");
        if (start < DateTime.Now)
            throw new ArgumentException("Нельзя забронировать на прошедшее время.");
    }

    /// Создание брони с повторной проверкой пересечений (защита от гонок).
    public async Task<ModelsBooking> CreateAsync(
        int userId, int placeId, DateTime start, DateTime end)
    {
        ValidateTimeRange(start, end);

        if (!await _db.Users.AnyAsync(u => u.Id == userId))
            throw new InvalidOperationException($"Клиент с Id={userId} не найден.");

        var place = await _db.Places.FindAsync(placeId)
            ?? throw new InvalidOperationException($"Помещение с Id={placeId} не найдено.");
        if (!place.IsActive)
            throw new InvalidOperationException("Помещение переведено в статус «неактивно».");

        var hasOverlap = await _db.Bookings.AnyAsync(b =>
            b.PlaceId == placeId
            && b.Status != StatusCancelled
            && b.StartAt < end && b.EndAt > start);

        if (hasOverlap)
            throw new InvalidOperationException(
                "На выбранное время помещение уже забронировано. Выберите другое время или место.");

        var booking = new ModelsBooking
        {
            UserId = userId,
            PlaceId = placeId,
            StartAt = start,
            EndAt = end,
            Status = StatusActive,
            CreatedAt = DateTime.UtcNow
        };
        _db.Bookings.Add(booking);
        await _db.SaveChangesAsync();
        return booking;
    }
}