using System.ComponentModel.DataAnnotations;

namespace ToirProfAPI.Dtos;

public class CreateWorkOrderDto
{
    public string Type { get; set; } = null!;
    public string Priority { get; set; } = null!;
    [Required(ErrorMessage = "Нужно и все")]
    public string Description { get; set; } = null!;
    public int EquipmentId { get; set; }
    public string? Reason { get; set; }
    public DateTime? PlannedDateStart { get; set; }
    public DateTime? PlannedDateEnd { get; set; }
}