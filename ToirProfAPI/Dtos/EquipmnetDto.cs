namespace ToirProfAPI.Dtos;

public class EquipmnetDto
{
    public int Id { get; set; }
    public string InventoreNumber { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Model { get; set; }
    public string Status { get; set; } = "";
    public string? WorkshopName { get; set; }

    public int? WorkshopId { get; set; }
    public string? SerialNumber { get; set; }
    public string? Manufacturer { get; set; }
    public DateOnly? CommisioningDate { get; set; }
    public DateOnly? AtWorkDate { get; set; }
}