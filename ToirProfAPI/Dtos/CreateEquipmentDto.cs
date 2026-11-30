namespace ToirProfAPI.Dtos;

public class CreateEquipmentDto
{
    public string InventoryNumber { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string Model { get; set; } = null!;
    public string? SerialNumber { get; set; }
    public string Manufacturer { get; set; } = null!;
    public DateOnly CommisioningDate { get; set; }
    public DateOnly AtWorkDate { get; set; }
    public int? WorkshopId { get; set; }
}