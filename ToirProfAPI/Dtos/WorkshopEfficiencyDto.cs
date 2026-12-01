namespace ToirProfAPI.Dtos;

public class WorkshopEfficiencyDto
{
    public int WorkshopId { get; set; }
    public string WorkshopName { get; set; } = "";
    public int TotalOrders { get; set; }
    public int Completed { get; set; }
    public double AvgHours { get; set; }
    public double DowntimeHours { get; set; }
}