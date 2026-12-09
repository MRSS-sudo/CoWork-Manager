using CoWorkManager.Data;
using CoWorkManager.Models;
using Microsoft.EntityFrameworkCore;

namespace CoWorkManager.Services;

public record SummaryReport
{
    public DateTime From { get; init; }
    public DateTime To { get; init; }
    public int TotalBookings { get; init; }
    public int ActiveBookings { get; init; }
    public int CancelledBookings { get; init; }
    public double TotalHours { get; init; }
    public double AvailableHours { get; init; }
    public int UniqueClients { get; init; }
    public int UniquePlaces { get; init; }
    public int ActivePlaces { get; init; }

    public double CancelRate => TotalBookings > 0
        ? (double)CancelledBookings / TotalBookings : 0;
    public double LoadRatio => AvailableHours > 0 ? TotalHours / AvailableHours : 0;
}

public record PlacePopularityRow
{
    public int PlaceId { get; init; }
    public string PlaceName { get; init; } = "";
    public string PlaceType { get; init; } = "";
    public int Capacity { get; init; }
    public int BookingsCount { get; init; }
    public double TotalHours { get; init; }
}

public record PlaceLoadRow
{
    public int PlaceId { get; init; }
    public string PlaceName { get; init; } = "";
    public string PlaceType { get; init; } = "";
    public int BookingsCount { get; init; }
    public double TotalHours { get; init; }
    public double AvailableHours { get; init; }
    public double Ratio { get; init; }
}

public record TopClientRow
{
    public int UserId { get; init; }
    public string FullName { get; init; } = "";
    public string Phone { get; init; } = "";
    public int BookingsCount { get; init; }
    public double TotalHours { get; init; }
}

public class ReportService
{
    private readonly AppDbContext _db;
    public ReportService(AppDbContext db) => _db = db;

    // ---------- Сводка за период ----------
    public async Task<SummaryReport> GetSummaryAsync(DateTime from, DateTime to)
    {
        var toExclusive = to.Date.AddDays(1);

        var all = await _db.Bookings.AsNoTracking()
            .Where(b => b.StartAt >= from && b.StartAt < toExclusive)
            .ToListAsync();

        var active = all.Where(b => b.Status == BookingService.StatusActive).ToList();
        var cancelled = all.Where(b => b.Status == BookingService.StatusCancelled).ToList();

        var totalHours = active.Sum(b => (b.EndAt - b.StartAt).TotalHours);
        var activePlaces = await _db.Places.CountAsync(p => p.IsActive);
        var days = Math.Max(1, (to.Date - from.Date).Days + 1);
        var hoursPerDay = BookingService.CloseHour - BookingService.OpenHour; // 14
        var availableHours = (double)days * hoursPerDay * activePlaces;

        return new SummaryReport
        {
            From = from,
            To = to,
            TotalBookings = all.Count,
            ActiveBookings = active.Count,
            CancelledBookings = cancelled.Count,
            TotalHours = totalHours,
            AvailableHours = availableHours,
            ActivePlaces = activePlaces,
            UniqueClients = active.Select(b => b.UserId).Distinct().Count(),
            UniquePlaces = active.Select(b => b.PlaceId).Distinct().Count(),
        };
    }

    // ---------- Популярность помещений (какие бронируют чаще) ----------
    public async Task<List<PlacePopularityRow>> GetPlacePopularityAsync(
        DateTime from, DateTime to)
    {
        var toExclusive = to.Date.AddDays(1);

        var bookings = await _db.Bookings.AsNoTracking()
            .Include(b => b.Place).ThenInclude(p => p.Type)
            .Where(b => b.Status == BookingService.StatusActive
                     && b.StartAt >= from && b.StartAt < toExclusive)
            .ToListAsync();

        return bookings
            .GroupBy(b => b.PlaceId)
            .Select(g => new PlacePopularityRow
            {
                PlaceId = g.Key,
                PlaceName = g.First().Place.Name,
                PlaceType = g.First().Place.Type.Name,
                Capacity = g.First().Place.Capacity,
                BookingsCount = g.Count(),
                TotalHours = g.Sum(b => (b.EndAt - b.StartAt).TotalHours),
            })
            .OrderByDescending(r => r.BookingsCount)
            .ThenByDescending(r => r.TotalHours)
            .ToList();
    }

    // ---------- Загрузка помещений ----------
    public async Task<List<PlaceLoadRow>> GetPlaceLoadAsync(DateTime from, DateTime to)
    {
        var toExclusive = to.Date.AddDays(1);
        var days = Math.Max(1, (to.Date - from.Date).Days + 1);
        var hoursPerDay = BookingService.CloseHour - BookingService.OpenHour;
        var available = (double)days * hoursPerDay;

        var places = await _db.Places.AsNoTracking()
            .Include(p => p.Type)
            .Where(p => p.IsActive)
            .ToListAsync();

        var bookings = await _db.Bookings.AsNoTracking()
            .Where(b => b.Status == BookingService.StatusActive
                     && b.StartAt >= from && b.StartAt < toExclusive)
            .ToListAsync();

        return places
            .Select(p =>
            {
                var pb = bookings.Where(b => b.PlaceId == p.Id).ToList();
                var hours = pb.Sum(b => (b.EndAt - b.StartAt).TotalHours);
                return new PlaceLoadRow
                {
                    PlaceId = p.Id,
                    PlaceName = p.Name,
                    PlaceType = p.Type.Name,
                    BookingsCount = pb.Count,
                    TotalHours = hours,
                    AvailableHours = available,
                    Ratio = available > 0 ? hours / available : 0,
                };
            })
            .OrderByDescending(r => r.Ratio)
            .ThenBy(r => r.PlaceId)
            .ToList();
    }

    // ---------- Топ клиентов (до 10) ----------
    public async Task<List<TopClientRow>> GetTopClientsAsync(
        DateTime from, DateTime to, int top = 10)
    {
        var toExclusive = to.Date.AddDays(1);

        var bookings = await _db.Bookings.AsNoTracking()
            .Include(b => b.User)
            .Where(b => b.Status == BookingService.StatusActive
                     && b.StartAt >= from && b.StartAt < toExclusive)
            .ToListAsync();

        return bookings
            .GroupBy(b => b.UserId)
            .Select(g => new TopClientRow
            {
                UserId = g.Key,
                FullName = g.First().User.FullName,
                Phone = g.First().User.Phone,
                BookingsCount = g.Count(),
                TotalHours = g.Sum(b => (b.EndAt - b.StartAt).TotalHours),
            })
            .OrderByDescending(r => r.BookingsCount)
            .ThenByDescending(r => r.TotalHours)
            .Take(top)
            .ToList();
    }
}