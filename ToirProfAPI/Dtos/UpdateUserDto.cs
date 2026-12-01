namespace ToirProfAPI.Dtos;

public class UpdateUserDto
{
    public string LastName { get; set; } = null!;
    public string FirstName { get; set; } = null!;
    public string? MiddleName { get; set; }
    public string? Phone { get; set; }
    public int? WorkshopId { get; set; }
    public int? RepairCrewId { get; set; }
}