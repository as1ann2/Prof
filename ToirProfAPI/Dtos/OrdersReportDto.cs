namespace ToirProfAPI.Dtos;

public class OrdersReportDto
{
    public List<CountItemDto> ByType { get; set; } = new();
    public List<CountItemDto> ByStatus { get; set; } = new();
}