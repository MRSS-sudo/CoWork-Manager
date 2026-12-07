using CoWorkManager.Data;
using CoWorkManager.Models;
using Microsoft.EntityFrameworkCore;

namespace CoWorkManager.Services;

public class PlaceTypeService
{
    private readonly AppDbContext _db;
    public PlaceTypeService(AppDbContext db) => _db = db;

    public Task<List<ModelsPlaceType>> GetAllAsync() =>
        _db.PlaceTypes.AsNoTracking().OrderBy(t => t.Name).ToListAsync();

    public async Task<ModelsPlaceType> AddAsync(string name)
    {
        name = (name ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(name))
            throw new ArgumentException("Название типа не может быть пустым.");
        if (name.Length > 100)
            throw new ArgumentException("Название типа не должно превышать 100 символов.");

        var exists = await _db.PlaceTypes
            .AnyAsync(t => t.Name.ToLower() == name.ToLower());
        if (exists)
            throw new InvalidOperationException($"Тип «{name}» уже существует.");

        var entity = new ModelsPlaceType { Name = name };
        _db.PlaceTypes.Add(entity);
        await _db.SaveChangesAsync();
        return entity;
    }

    public async Task DeleteAsync(int id)
    {
        var type = await _db.PlaceTypes.FindAsync(id)
            ?? throw new InvalidOperationException($"Тип с Id={id} не найден.");
        if (await _db.Places.AnyAsync(p => p.TypeId == id))
            throw new InvalidOperationException(
                "Нельзя удалить тип: к нему привязаны помещения. Сначала смените их тип.");
        _db.PlaceTypes.Remove(type);
        await _db.SaveChangesAsync();
    }
}