namespace ToirProfAPI.Dtos;

public class CompleteWorkOrderDto
{
    public string Report { get; set; } = "";
    public List<MaterialUseDto> Materials { get; set; } = new();
}