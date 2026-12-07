using CoWorkManager.Data;
using CoWorkManager.Models;
using Microsoft.EntityFrameworkCore;

namespace CoWorkManager.Services;

public enum DeletePlaceResult { HardDeleted, SoftDeactivated }

public class PlaceService
{
    private readonly AppDbContext _db;
    public PlaceService(AppDbContext db) => _db = db;

    public Task<List<ModelsPlace>> GetAllAsync() =>
        _db.Places.AsNoTracking()
            .Include(p => p.Type)
            .OrderBy(p => p.Name)
            .ToListAsync();

    public async Task<ModelsPlace> AddAsync(string name, int typeId, int capacity)
    {
        ValidateName(name);
        ValidateCapacity(capacity);

        if (!await _db.PlaceTypes.AnyAsync(t => t.Id == typeId))
            throw new InvalidOperationException($"Тип с Id={typeId} не существует.");

        var place = new ModelsPlace
        {
            Name = name.Trim(),
            TypeId = typeId,
            Capacity = capacity,
            IsActive = true
        };
        _db.Places.Add(place);
        await _db.SaveChangesAsync();
        await _db.Entry(place).Reference(p => p.Type).LoadAsync();
        return place;
    }

    public async Task<ModelsPlace> RenameAsync(int id, string newName)
    {
        ValidateName(newName);
        var place = await _db.Places.Include(p => p.Type)
            .FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new InvalidOperationException($"Помещение Id={id} не найдено.");
        place.Name = newName.Trim();
        await _db.SaveChangesAsync();
        return place;
    }

    public async Task<ModelsPlace> ChangeCapacityAsync(int id, int capacity)
    {
        ValidateCapacity(capacity);
        var place = await _db.Places.Include(p => p.Type)
            .FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new InvalidOperationException($"Помещение Id={id} не найдено.");
        place.Capacity = capacity;
        await _db.SaveChangesAsync();
        return place;
    }

    public async Task<ModelsPlace> ChangeTypeAsync(int id, int typeId)
    {
        if (!await _db.PlaceTypes.AnyAsync(t => t.Id == typeId))
            throw new InvalidOperationException($"Тип с Id={typeId} не существует.");
        var place = await _db.Places.Include(p => p.Type)
            .FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new InvalidOperationException($"Помещение Id={id} не найдено.");
        place.TypeId = typeId;
        await _db.SaveChangesAsync();
        await _db.Entry(place).Reference(p => p.Type).LoadAsync();
        return place;
    }

    public async Task<DeletePlaceResult> DeleteAsync(int id)
    {
        var place = await _db.Places.FindAsync(id)
            ?? throw new InvalidOperationException($"Помещение Id={id} не найдено.");

        if (await _db.Bookings.AnyAsync(b => b.PlaceId == id))
        {
            // есть брони — мягкое удаление (деактивация)
            place.IsActive = false;
            await _db.SaveChangesAsync();
            return DeletePlaceResult.SoftDeactivated;
        }

        _db.Places.Remove(place);
        await _db.SaveChangesAsync();
        return DeletePlaceResult.HardDeleted;
    }

    private static void ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Название помещения не может быть пустым.");
        if (name.Trim().Length > 200)
            throw new ArgumentException("Название не должно превышать 200 символов.");
    }

    private static void ValidateCapacity(int capacity)
    {
        if (capacity < 1)
            throw new ArgumentException("Вместимость должна быть не меньше 1.");
        if (capacity > 1000)
            throw new ArgumentException("Вместимость не может превышать 1000.");
    }
}