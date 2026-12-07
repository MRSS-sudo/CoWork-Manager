namespace CoWorkManager.Models;

public class ModelsUser
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    // Навигационное свойство
    public List<ModelsBooking> Bookings { get; set; } = new();
}