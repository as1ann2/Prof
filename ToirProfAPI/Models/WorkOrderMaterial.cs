namespace ToirProfAPI.Models;

public partial class WorkOrderMaterial
{
    public int Id { get; set; }

    public int WorkOrderId { get; set; }

    public int MaterialId { get; set; }

    public decimal Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public DateTime WriteOffDate { get; set; }

    public virtual Material Material { get; set; } = null!;

    public virtual WorkOrder WorkOrder { get; set; } = null!;
}