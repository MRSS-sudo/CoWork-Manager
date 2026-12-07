namespace CoWorkManager.Models;

public class ModelsBooking
{
    public int Id { get; set; }
    
    public int UserId { get; set; }
    public int PlaceId { get; set; }
    
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? CancelledAt { get; set; } // Может быть NULL, если бронь не отменена

    // Навигационные свойства
    public ModelsUser User { get; set; } = null!;
    public ModelsPlace Place { get; set; } = null!;
}