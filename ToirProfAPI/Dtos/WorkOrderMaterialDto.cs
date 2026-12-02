namespace ToirProfAPI.Dtos;

public class WorkOrderMaterialDto
{
    public int MaterialId { get; set; }
    public string? MaterialName { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Total { get; set; }
    public DateTime WriteOffDate { get; set; }
}