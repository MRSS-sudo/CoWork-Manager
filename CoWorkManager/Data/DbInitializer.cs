using CoWorkManager.Models;
using Microsoft.EntityFrameworkCore;

namespace CoWorkManager.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(AppDbContext db)
    {
        // Если миграции есть — применяем их, иначе создаём схему напрямую
        var pending = await db.Database.GetPendingMigrationsAsync();
        var applied = await db.Database.GetAppliedMigrationsAsync();
        if (pending.Any() || applied.Any())
            await db.Database.MigrateAsync();
        else
            await db.Database.EnsureCreatedAsync();

        // Seed: типы помещений
        if (!await db.PlaceTypes.AnyAsync())
        {
            db.PlaceTypes.AddRange(
                new ModelsPlaceType { Name = "Переговорная" },
                new ModelsPlaceType { Name = "Рабочий стол" },
                new ModelsPlaceType { Name = "Open space" }
            );
            await db.SaveChangesAsync();
        }
        // Seed: пользователи (по ТЗ — минимум 3)
        if (!await db.Users.AnyAsync())
        {
            db.Users.AddRange(
                new ModelsUser { FullName = "Иванов Иван Иванович", Email = "ivanov@cowork.ru",
                    Phone = "79001234567", CreatedAt = DateTime.UtcNow },
                new ModelsUser { FullName = "Петрова Анна Сергеевна", Email = "petrova@cowork.ru", 
                    Phone = "79007654321", CreatedAt = DateTime.UtcNow },
                new ModelsUser { FullName = "Сидоров Пётр Алексеевич", Email = "sidorov@cowork.ru", 
                    Phone = "79005555555", CreatedAt = DateTime.UtcNow }
            );
            await db.SaveChangesAsync();
        }

        // Seed: помещения (по ТЗ — минимум 4)
        if (!await db.Places.AnyAsync())
        {
            var types = await db.PlaceTypes.OrderBy(t => t.Id).ToListAsync();
            db.Places.AddRange(
                new ModelsPlace { Name = "Переговорная «Альфа»", TypeId = types[0].Id, 
                    Capacity = 8, IsActive = true },
                new ModelsPlace { Name = "Переговорная «Бета»", TypeId = types[0].Id, 
                    Capacity = 12, IsActive = true },
                new ModelsPlace { Name = "Стол №1 (тихий)", TypeId = types[1].Id,
                    Capacity = 1, IsActive = true },
                new ModelsPlace { Name = "Стол №2 (у окна)", TypeId = types[1].Id, 
                    Capacity = 1, IsActive = true }
            );
            await db.SaveChangesAsync();
        }
    }
}