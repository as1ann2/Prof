namespace ToirProfAPI.Dtos;

public class StatusChangeDto
{
    public string Action { get; set; } = null!;
    public string? OldStatus { get; set; }
    public string? NewStatus { get; set; }
    public int? UserId { get; set; }
    public DateTime Date { get; set; }
}