using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using ToirProfAPI.Dtos;
using ToirProfAPI.Models;

namespace ToirProfAPI.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize(Roles = "руководитель, инженер, администратор")]
public class AnalyticsController : ControllerBase
{
    private readonly ToirProfContext _context;

    public AnalyticsController(ToirProfContext context)
    {
        _context = context;
    }

    [HttpGet("equipment-status")]
    public async Task<ActionResult<ApiResponce<List<CountItemDto>>>> GetEquipmentStatus(int? workshopId)
    {
        var query = _context.Equipments.AsQueryable();
        
        if (workshopId.HasValue)
            query = query.Where(w => w.WorkshopId == workshopId.Value);
        var items = await query 
            .GroupBy(e => e.Status)
            .Select(g => new CountItemDto{Name = g.Key, Count = g.Count()})
            .ToListAsync();
        return Ok(ApiResponce<List<CountItemDto>>.Ok(items));
    }
    
    [HttpGet("orders")]
    public async Task<ActionResult<ApiResponce<OrdersReportDto>>> GetOrders(
        int? workshopId, DateTime? from, DateTime? to, string? type)
    {
        var query = _context.WorkOrders.AsQueryable();
        
        if (workshopId.HasValue)
            query = query.Where(w => w.Equipment.WorkshopId == workshopId.Value);
        if (from.HasValue)
            query = query.Where(w => w.DateCreate >= from.Value);
        if (to.HasValue)
            query = query.Where(w => w.DateCreate <= to.Value);
        if (!string.IsNullOrWhiteSpace(type))
            query = query.Where(w => w.Type == type);

        var report = new OrdersReportDto();

        report.ByType = await query
            .GroupBy(w => w.Type)
            .Select(g => new CountItemDto { Name = g.Key, Count = g.Count() })
            .ToListAsync();

        report.ByStatus = await query
            .GroupBy(w => w.Status)
            .Select(g => new CountItemDto { Name = g.Key, Count = g.Count() })
            .ToListAsync();

        return Ok(ApiResponce<OrdersReportDto>.Ok(report));
    }
    
    [HttpGet("crews")]
    public async Task<ActionResult<ApiResponce<List<CrewEfficiencyDto>>>> GetCrewEfficiency(
        DateTime? from, DateTime? to)
    {
        var query = _context.WorkOrders
            .Where(w => w.RepairCrewsId != null && w.FactDateStart != null && w.FactDateEnd != null);

        if (from.HasValue)
            query = query.Where(w => w.FactDateEnd >= from.Value);
        if (to.HasValue)
            query = query.Where(w => w.FactDateEnd <= to.Value);

        var done = await query
            .Select(w => new { w.RepairCrewsId, w.FactDateStart, w.FactDateEnd })
            .ToListAsync();
        
        var crews = await _context.RepairCrews.ToListAsync();
        
        var result = new List<CrewEfficiencyDto>();
        foreach (var crew in crews)
        {
            var mine = done.Where(x => x.RepairCrewsId == crew.Id).ToList();
            
            double avg = 0;
            if (mine.Count > 0)
                avg = mine.Average(x => (x.FactDateEnd!.Value - x.FactDateStart!.Value).TotalHours);

            result.Add(new CrewEfficiencyDto
            {
                CrewId = crew.Id,
                CrewName = crew.Name,
                Completed = mine.Count,
                AvgHours = Math.Round(avg, 1)
            });
        }

        return Ok(ApiResponce<List<CrewEfficiencyDto>>.Ok(
            result.OrderByDescending(r => r.Completed).ToList()));
    }
    
    
    
    
    [HttpGet("workshops")]
    public async Task<ActionResult<ApiResponce<List<WorkshopEfficiencyDto>>>> GetWorkshopEfficiency(
        DateTime? from, DateTime? to)
    {
        var query = _context.WorkOrders.AsQueryable();

        if (from.HasValue)
            query = query.Where(w => w.DateCreate >= from.Value);
        if (to.HasValue)
            query = query.Where(w => w.DateCreate <= to.Value);
        
        var data = await query
            .Select(w => new { WorkshopId = w.Equipment.WorkshopId, w.FactDateStart, w.FactDateEnd })
            .ToListAsync();

        var workshops = await _context.Workshops.ToListAsync();

        var result = new List<WorkshopEfficiencyDto>();
        foreach (var ws in workshops)
        {
            var mine = data.Where(x => x.WorkshopId == ws.Id).ToList();
            var finished = mine.Where(x => x.FactDateStart != null && x.FactDateEnd != null).ToList();

            double avg = 0, total = 0;
            if (finished.Count > 0)
            {
                var hours = finished
                    .Select(x => (x.FactDateEnd!.Value - x.FactDateStart!.Value).TotalHours)
                    .ToList();
                avg = hours.Average();
                total = hours.Sum();
            }

            result.Add(new WorkshopEfficiencyDto
            {
                WorkshopId = ws.Id,
                WorkshopName = ws.Name,
                TotalOrders = mine.Count,
                Completed = finished.Count,
                AvgHours = Math.Round(avg, 1),
                DowntimeHours = Math.Round(total, 1)
            });
        }

        return Ok(ApiResponce<List<WorkshopEfficiencyDto>>.Ok(result));
    }
    
    
    [HttpGet("downtime")]
    public async Task<ActionResult<ApiResponce<List<DowntimePointDto>>>> GetDowntime(
        DateTime? from, DateTime? to, int? workshopId, string groupBy = "day")
    {
        if (groupBy != "day" && groupBy != "week")
            return BadRequest(ApiResponce<List<DowntimePointDto>>.Fail(
                "groupBy должен быть «day» или «week»", "VALIDATION_ERROR"));

        var query = _context.WorkOrders
            .Where(w => w.FactDateStart != null && w.FactDateEnd != null);

        if (from.HasValue)
            query = query.Where(w => w.FactDateEnd >= from.Value);
        if (to.HasValue)
            query = query.Where(w => w.FactDateEnd <= to.Value);
        if (workshopId.HasValue)
            query = query.Where(w => w.Equipment.WorkshopId == workshopId.Value);

        var data = await query.Select(w => new { w.FactDateStart, w.FactDateEnd }).ToListAsync();

        var points = data
            .GroupBy(x => groupBy == "day"
                ? x.FactDateEnd!.Value.Date
                : StartOfWeek(x.FactDateEnd!.Value))
            .OrderBy(g => g.Key)
            .Select(g => new DowntimePointDto
            {
                Period = g.Key.ToString("yyyy-MM-dd"),
                Hours = Math.Round(g.Sum(x => (x.FactDateEnd!.Value - x.FactDateStart!.Value).TotalHours), 1)
            })
            .ToList();

        return Ok(ApiResponce<List<DowntimePointDto>>.Ok(points));
    }

    private static DateTime StartOfWeek(DateTime d)
    {
        var diff = (7 + (int)d.DayOfWeek - 1) % 7;
        return d.Date.AddDays(-diff);
    }
    [HttpGet("dashboard")]
    public async Task<ActionResult<ApiResponce<DashboardDto>>> GetDashboard()
    {
        var dto = new DashboardDto();

        dto.TotalEquipment = await _context.Equipments.CountAsync();
        dto.EquipmentByStatus = await _context.Equipments
            .GroupBy(e => e.Status)
            .Select(g => new CountItemDto{Name = g.Key, Count = g.Count()})
            .ToListAsync();
        
        dto.OrdersByStatus = await _context.WorkOrders
            .GroupBy(w => w.Status)
            .Select(g => new CountItemDto { Name = g.Key, Count = g.Count() })
            .ToListAsync();

        dto.OrdersByType = await _context.WorkOrders
            .GroupBy(w => w.Type)
            .Select(g => new CountItemDto { Name = g.Key, Count = g.Count() })
            .ToListAsync();
        
        var done = await _context.WorkOrders
            .Where(w => w.FactDateStart != null && w.FactDateEnd != null)
            .Select(w => new {w.RepairCrewsId, w.FactDateStart, w.FactDateEnd})
            .ToListAsync();
        if (done.Count > 0)
        {
            var hours = done.Select(x => (x.FactDateEnd!.Value - x.FactDateStart!.Value).TotalHours).ToList();
            dto.AvgCompletionHours = Math.Round(hours.Average(), 1);
            dto.TotalDowntimeHours = Math.Round(hours.Sum(), 1);
        }

        var top = done
            .Where(x => x.RepairCrewsId != null)
            .GroupBy(x => x.RepairCrewsId)
            .OrderByDescending(g => g.Count())
            .FirstOrDefault();

        if (top != null)
        {
            dto.TopCrewCompleted = top.Count();
            dto.TopCrewName = await _context.RepairCrews
                .Where(c => c.Id == top.Key)
                .Select(c => c.Name)
                .FirstOrDefaultAsync();
        }
        return Ok(ApiResponce<DashboardDto>.Ok(dto));

    }
    
}