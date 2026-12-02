namespace ToirProfAPI.Dtos;

public class WorkOrderDto
{
    public int Id { get; set; }
    public string Number { get; set; } = null!;
    public string Type { get; set; } = null!;
    public string? Priority { get; set; }
    public string Description { get; set; } = null!;
    public int EquipmentId { get; set; }
    public string? EquipmentName { get; set; }
    public int? RepairCrewId { get; set; }
    public string? RepairCrewName { get; set; }
    public string Status { get; set; } = null!;
    public DateTime? DateCreate { get; set; }
    public DateTime? PlannedDateStart { get; set; }
    public DateTime? FactDateStart { get; set; }
    public DateTime? PlannedDateEnd { get; set; }
    public DateTime? FactDateEnd { get; set; }
    public string? Report { get; set; }
    public string? ReasonRefusal { get; set; }
    public List<WorkOrderMaterialDto> Materials { get; set; } = new();
    public List<StatusChangeDto> Timeline { get; set; } = new();
}
