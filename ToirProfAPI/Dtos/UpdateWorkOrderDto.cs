namespace ToirProfAPI.Dtos;

public class UpdateWorkOrderDto
{
    public string Description { get; set; } = "";
    public DateTime PlannedDateStart { get; set; }
    public DateTime PlannedDateEnd { get; set; }
}