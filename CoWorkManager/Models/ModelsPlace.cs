namespace CoWorkManager.Models;

public class ModelsPlace
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int TypeId { get; set; }
    public int Capacity { get; set; }
    public bool IsActive { get; set; } // INTEGER в SQLite

    // Навигационные свойства
    public ModelsPlaceType Type { get; set; } = null!;
    public List<ModelsBooking> Bookings { get; set; } = new();
}