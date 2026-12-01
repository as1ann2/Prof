namespace ToirProfAPI.Dtos;

public class UpdateEquipmentDto
{
    public string Name { get; set; } = null!;
    public string Model { get; set; } = null!;
    public string? SerialNumber { get; set; }
    public string Manufacturer { get; set; } = null!;
    public int? WorkshopId { get; set; }
}