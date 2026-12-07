namespace CoWorkManager.Models;

public class ModelsPlaceType
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    // Навигационное свойство
    public List<ModelsPlace> Places { get; set; } = new();
}