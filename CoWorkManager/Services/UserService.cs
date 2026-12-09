using CoWorkManager.Data;
using CoWorkManager.Models;
using Microsoft.EntityFrameworkCore;

namespace CoWorkManager.Services;

public class UserService
{
    private readonly AppDbContext _db;
    public UserService(AppDbContext db) => _db = db;

    public Task<List<ModelsUser>> GetAllAsync() =>
        _db.Users.AsNoTracking()
            .OrderBy(u => u.FullName)
            .ToListAsync();

    public async Task<ModelsUser> AddAsync(string fullName, string email, string phone)
    {
        ValidateFullName(fullName);
        ValidateEmail(email);
        ValidatePhone(phone);

        email = email.Trim().ToLowerInvariant();

        if (await _db.Users.AnyAsync(u => u.Email == email))
            throw new InvalidOperationException($"Пользователь с email «{email}» уже существует.");

        var user = new ModelsUser
        {
            FullName = fullName.Trim(),
            Email = email,
            Phone = phone.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return user;
    }

    public async Task DeleteAsync(int id)
    {
        var user = await _db.Users.FindAsync(id)
            ?? throw new InvalidOperationException($"Пользователь Id={id} не найден.");

        if (await _db.Bookings.AnyAsync(b => b.UserId == id))
            throw new InvalidOperationException("Нельзя удалить пользователя: у него есть бронирования. Сначала отмените или удалите их.");

        _db.Users.Remove(user);
        await _db.SaveChangesAsync();
    }

    private static void ValidateFullName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Имя не может быть пустым.");
        var t = name.Trim();
        if (t.Length < 2)
            throw new ArgumentException("Имя должно содержать минимум 2 символа.");
        if (t.Length > 150)
            throw new ArgumentException("Имя не должно превышать 150 символов.");
    }

    private static void ValidateEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email не может быть пустым.");
        var t = email.Trim();
        if (t.Length > 100)
            throw new ArgumentException("Email не должен превышать 100 символов.");

        var at = t.IndexOf('@');
        if (at <= 0 || at == t.Length - 1 || t.IndexOf('.', at) < 0)
            throw new ArgumentException("Неверный формат email. Пример: student@cowork.ru");
    }

    private static void ValidatePhone(string phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
            throw new ArgumentException("Телефон не может быть пустым.");
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        if (digits.Length < 10)
            throw new ArgumentException("Телефон должен содержать не менее 10 цифр.");
        if (digits.Length > 20)
            throw new ArgumentException("Телефон не должен содержать более 20 цифр.");
    }
}