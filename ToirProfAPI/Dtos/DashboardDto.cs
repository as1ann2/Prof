namespace ToirProfAPI.Dtos;

public class CountItemDto
{
    public string Name { get; set; } = "";
    public int Count { get; set; }
}

public class DashboardDto
{
    public int TotalEquipment { get; set; }
    public List<CountItemDto> EquipmentByStatus { get; set; } = new();
    public List<CountItemDto> OrdersByStatus { get; set; } = new();
    public List<CountItemDto> OrdersByType { get; set; } = new();
    public double AvgCompletionHours { get; set; }
    public double TotalDowntimeHours { get; set; }
    public string? TopCrewName { get; set; }
    public int TopCrewCompleted { get; set; }
}