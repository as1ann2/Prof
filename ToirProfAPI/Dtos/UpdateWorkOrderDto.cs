namespace ToirProfAPI.Dtos;

public class UpdateWorkOrderDto
{
    public string Description { get; set; } = "";
    public DateTime PlannedDateStart { get; set; }
    public DateTime PlannedDateEnd { get; set; }
}

public class CompleteWorkOrderDto { public string Report { get; set; } = ""; }

public class CancelWorkOrderDto { public string Reason { get; set; } = ""; }