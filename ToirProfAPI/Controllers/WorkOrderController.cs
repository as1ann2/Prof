using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ToirProfAPI.Dtos;
using ToirProfAPI.Models;
using ToirProfAPI.Services;

namespace ToirProfAPI.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class WorkOrderController : ControllerBase
{
    private readonly ToirProfContext _context;

    public WorkOrderController(ToirProfContext context)
    {
        _context = context;
    }
            
    private IQueryable<WorkOrder> Orders() =>
        _context.WorkOrders.Include(w => w.Equipment).Include(w => w.RepairCrews);
    
    private void Log(int orderId, string action, string? oldValue, string? newValue)
    {
        int? userId = int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var uid) ? uid : null;
        _context.OperationLogs.Add(new OperationLog
        {
            UserId = userId,
            TypeEntity = "заявка",
            EntityId = orderId,
            Action = action,
            OldValue = oldValue,
            NewValue = newValue,
            DateOperation = DateTime.Now
        });
    }
    
    private void ChangeEquipmentStatus(Equipment equipment, string newStatus)
    {
        if (equipment.Status == "выведено из эксплуатации" ||
            equipment.Status == newStatus)
            return;

        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(userIdClaim, out var userId))
            throw new InvalidOperationException("Не удалось получить ID пользователя из JWT.");

        _context.HistoryEquipments.Add(new HistoryEquipment
        {
            EquipmentId = equipment.Id,
            OldStatus = equipment.Status,
            NewStatus = newStatus,
            DateChange = DateTime.Now,
            UserId = userId
        });

        equipment.Status = newStatus;
        equipment.LastUpdate = DateTime.Now;
    }

    private static WorkOrderDto ToDto(WorkOrder w) => new WorkOrderDto
    {
        Id = w.Id,
        Number = w.Number,
        Type = w.Type,
        Priority = w.Priority,
        Description = w.Description,
        EquipmentId = w.EquipmentId,
        EquipmentName = w.Equipment?.Name,
        RepairCrewId = w.RepairCrewsId,
        RepairCrewName = w.RepairCrews?.Name,
        Status = w.Status,
        DateCreate = w.DateCreate,
        PlannedDateStart = w.PlannedDateStart,
        FactDateStart = w.FactDateStart,
        PlannedDateEnd = w.PlannedDateEnd,
        FactDateEnd = w.FactDateEnd,
        Report = w.Report
    };



    [HttpGet]
    public async Task<ActionResult<ApiResponce<List<WorkOrderDto>>>> GetWorkOrders(
        string? status, string? priority, string? type, int? equipmentId, int? crewId, int? workshopId)
    {
        var query = Orders();
        if (User.IsInRole("мастер"))
        {
            var ws = User.GetWorkshopId();
            query = query.Where(w => ws.HasValue && w.Equipment.WorkshopId == ws);
        }

        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(w => w.Status == status);
        if (!string.IsNullOrWhiteSpace(priority)) query = query.Where(w => w.Priority == priority);
        if (!string.IsNullOrWhiteSpace(type)) query = query.Where(w => w.Type == type);
        if (equipmentId.HasValue) query = query.Where(w => w.EquipmentId == equipmentId.Value);
        if (crewId.HasValue) query = query.Where(w => w.RepairCrewsId == crewId.Value);
        if (workshopId.HasValue) query = query.Where(w => w.Equipment.WorkshopId == workshopId.Value);

        var orders = await query.OrderByDescending(w => w.DateCreate).ToListAsync();
        return Ok(ApiResponce<List<WorkOrderDto>>.Ok(orders.Select(ToDto).ToList()));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponce<WorkOrderDto>>> GetWorkOrder(int id)
    {
        var order = await Orders().FirstOrDefaultAsync(w => w.Id == id);
        if (order == null)
            return NotFound(ApiResponce<WorkOrderDto>.Fail("Заявка не найдена", "NOT_FOUND"));

        var dto = ToDto(order);

        dto.Materials = await _context.WorkOrderMaterials
            .Where(m => m.WorkOrderId == id)
            .Select(m => new WorkOrderMaterialDto
            {
                MaterialId = m.MaterialId,
                MaterialName = m.Material != null ? m.Material.Name : null,
                Quantity = m.Quantity,  
                UnitPrice = m.UnitPrice,
                Total = m.Quantity * m.UnitPrice,
                WriteOffDate = m.WriteOffDate
            })
            .ToListAsync();

        dto.Timeline = await _context.OperationLogs
            .Where(l => l.TypeEntity == "заявка" && l.EntityId == id
                                                 && (l.Action == "создание" || l.Action == "изменение статуса"))
            .OrderBy(l => l.DateOperation)
            .Select(l => new StatusChangeDto
            {
                Action = l.Action,
                OldStatus = l.OldValue,
                NewStatus = l.NewValue,
                UserId = l.UserId,
                Date = l.DateOperation
            })
            .ToListAsync();

        return Ok(ApiResponce<WorkOrderDto>.Ok(dto));
    }



    [Authorize(Roles = "инженер, мастер, администратор")]
    [HttpPost]
    public async Task<ActionResult<ApiResponce<WorkOrderDto>>> CreateWorkOrder(CreateWorkOrderDto dto)
    {
        var now = DateTime.Now;
        var types = new[] { "плановая", "аварийная", "текущая" };
        var priorities = new[] { "низкий", "средний", "высокий", "критический" };

        // if (string.IsNullOrWhiteSpace(dto.Description))
        //     return BadRequest(ApiResponce<WorkOrderDto>.Fail("Поле «описание» не может быть пустым", "VALIDATION_ERROR"));
        // if (!types.Contains(dto.Type))
        //     return BadRequest(ApiResponce<WorkOrderDto>.Fail("Недопустимый тип заявки", "VALIDATION_ERROR"));
        // if (!priorities.Contains(dto.Priority))
        //     return BadRequest(ApiResponce<WorkOrderDto>.Fail("Недопустимый приоритет", "VALIDATION_ERROR"));
        // if (dto.Type == "аварийная" && string.IsNullOrWhiteSpace(dto.Reason))
        //     return BadRequest(ApiResponce<WorkOrderDto>.Fail("Причина обязательна для аварийных заявок", "VALIDATION_ERROR"));
        // if (dto.PlannedDateStart < now)
        //     return BadRequest(ApiResponce<WorkOrderDto>.Fail("Плановая дата начала не может быть в прошлом", "VALIDATION_ERROR"));
        // if (dto.PlannedDateEnd <= dto.PlannedDateStart)
        //     return BadRequest(ApiResponce<WorkOrderDto>.Fail("Плановая дата окончания должна быть позже плановой даты начала", "VALIDATION_ERROR"));
        //
        var equipment = await _context.Equipments.FindAsync(dto.EquipmentId);
        if (equipment == null)
            return NotFound(ApiResponce<WorkOrderDto>.Fail("Оборудование не найдено", "NOT_FOUND"));
        if (equipment.Status == "выведено из эксплуатации")
            return BadRequest(ApiResponce<WorkOrderDto>.Fail("Оборудование выведено из эксплуатации", "VALIDATION_ERROR"));

 
        var prefix = $"Z-{now.Year}-";
        var last = await _context.WorkOrders
            .Where(w => w.Number.StartsWith(prefix))
            .OrderByDescending(w => w.Number)
            .Select(w => w.Number)
            .FirstOrDefaultAsync();
        var next = last == null ? 1 : int.Parse(last.Substring(prefix.Length)) + 1;

        int? userId = int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var uid) ? uid : null;

        var order = new WorkOrder
        {
            Number = $"{prefix}{next:D4}",
            Type = dto.Type,
            Priority = dto.Priority,
            Description = dto.Type == "аварийная" ? $"{dto.Description}. Причина: {dto.Reason}" : dto.Description,
            ReasonRefusal = "",
            Equipment = equipment,
            CreatedBy = userId,
            Status = "создана",
            DateCreate = now,
            PlannedDateStart = dto.PlannedDateStart,
            PlannedDateEnd = dto.PlannedDateEnd
        };

        _context.WorkOrders.Add(order);
        Log(order.Id, "создание", null, "создана");
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetWorkOrder), new { id = order.Id },
            ApiResponce<WorkOrderDto>.Ok(ToDto(order), "Заявка создана"));
    }

    [Authorize(Roles = "инженер, мастер, администратор")]
    [HttpPost("from-schedule/{scheduleId:int}")]
    public async Task<ActionResult<ApiResponce<WorkOrderDto>>> CreateFromSchedule(int scheduleId)
    {
        var schedule = await _context.PlanSchedules
            .Include(s => s.TypeMaintenance)
            .Include(p => p.Equipment)
            .FirstOrDefaultAsync(p=>p.Id == scheduleId);
        
        if (schedule == null)
            return NotFound(ApiResponce<WorkOrderDto>.Fail("Запись графика не найдена", "NOT_FOUND"));
        if (schedule.Status == "выполнено" || schedule.Status == "отменено")
            return Conflict(ApiResponce<WorkOrderDto>.Fail("Запись нульзя использовать", "CONFLICT"));
        if (await _context.WorkOrders.AnyAsync(w => w.PlanScheduleId == schedule.Id))
            return Conflict(ApiResponce<WorkOrderDto>.Fail("Заявка уже создана", "CONFLICT"));
        if (schedule.Equipment == null || schedule.Equipment.Status == "выведено из эксплуатации")
            return Conflict(ApiResponce<WorkOrderDto>.Fail("Выведено из эксплуатации", "CONFLICT"));
        if (User.IsInRole("мастер") && schedule.Equipment.WorkshopId != User.GetWorkshopId())
            return StatusCode(403, ApiResponce<WorkOrderDto>.Fail(
                "Мастер может создавать заявки только для оборудования своего цеха", "FORBIDDEN"));
        var now = DateTime.Now;
        var start = schedule.PlanDate.ToDateTime(new TimeOnly(8,0));
        if (start < now) start = now;
        var hours = schedule.TypeMaintenance?.PlanTimeInHours ?? 1;
        var end = start.AddHours(hours);

        var prefix = $"Z-{now.Year}-";
        var last = await _context.WorkOrders
            .Where(w => w.Number.StartsWith(prefix))
            .OrderByDescending(w => w.Number)
            .Select(w => w.Number)
            .FirstOrDefaultAsync();
        var next = last == null ? 1 : int.Parse(last.Substring(prefix.Length)) + 1;

        int? userId = int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var uid) ? uid : null;

        var order = new WorkOrder
        {
            Number = $"{prefix}{next:D4}",
            Type = "плановая",
            Priority = "средний",
            Description = $"Плановое ТО: {schedule.TypeMaintenance?.Name}",
            ReasonRefusal = "",
            EquipmentId = schedule.EquipmentId!.Value,
            PlanScheduleId = scheduleId,
            CreatedBy = userId,
            Status = "создана",
            DateCreate = now,
            PlannedDateStart = start,
            PlannedDateEnd = end
        };
        _context.WorkOrders.Add(order);
        Log(order.Id, "создание", null, "создана");
        await _context.SaveChangesAsync();
        order.Equipment = schedule.Equipment!;
        return CreatedAtAction(nameof(GetWorkOrder), new { id = order.Id },
            ApiResponce<WorkOrderDto>.Ok(ToDto(order), "Заявка создана из графика"));


    }

    [Authorize(Roles = "инженер, мастер, администратор")]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiResponce<WorkOrderDto>>> UpdateWorkOrder(int id, UpdateWorkOrderDto dto)
    {
        var order = await Orders().FirstOrDefaultAsync(w => w.Id == id);
        if (order == null)
            return NotFound(ApiResponce<WorkOrderDto>.Fail("Заявка не найдена", "NOT_FOUND"));
        
        int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var userId);
        if (order.CreatedBy != userId && !User.IsInRole("мастер") && !User.IsInRole("администратор"))
            return StatusCode(403, ApiResponce<WorkOrderDto>.Fail("Недостаточно прав", "FORBIDDEN"));

        if (order.Status == "выполнена" || order.Status == "закрыта" || order.Status == "отменена")
            return Conflict(ApiResponce<WorkOrderDto>.Fail("Заявку в этом статусе изменять нельзя", "CONFLICT"));

        if (string.IsNullOrWhiteSpace(dto.Description))
            return BadRequest(ApiResponce<WorkOrderDto>.Fail("Поле «описание» не может быть пустым", "VALIDATION_ERROR"));
        if (dto.PlannedDateEnd <= dto.PlannedDateStart)
            return BadRequest(ApiResponce<WorkOrderDto>.Fail("Плановая дата окончания должна быть позже плановой даты начала", "VALIDATION_ERROR"));
        if (dto.PlannedDateStart < order.DateCreate)
            return BadRequest(ApiResponce<WorkOrderDto>.Fail("Плановая дата начала не может быть раньше создания заявки", "VALIDATION_ERROR"));

        order.Description = dto.Description;
        order.PlannedDateStart = dto.PlannedDateStart;
        order.PlannedDateEnd = dto.PlannedDateEnd;
        Log(order.Id, "обновление", null, "описание и плановые даты изменены");
        await _context.SaveChangesAsync();

        return Ok(ApiResponce<WorkOrderDto>.Ok(ToDto(order), "Заявка обновлена"));
    }

    [Authorize(Roles = "инженер, мастер, администратор")]
    [HttpDelete("{id:int}")]
    public async Task<ActionResult<ApiResponce<object>>> DeleteWorkOrder(int id)
    {
        var order = await _context.WorkOrders.FindAsync(id);
        if (order == null)
            return NotFound(ApiResponce<object>.Fail("Заявка не найдена", "NOT_FOUND"));
        if (order.Status != "создана")
            return Conflict(ApiResponce<object>.Fail("Удалить можно только заявку в статусе «создана»", "CONFLICT"));

        Log(order.Id, "удаление", order.Number, null);
        _context.WorkOrders.Remove(order);
        await _context.SaveChangesAsync();
        return Ok(ApiResponce<object>.Ok(null!, "Заявка удалена"));
    }
    

    [Authorize(Roles = "инженер, мастер, администратор")]
    [HttpPut("{id:int}/assign")]
    public async Task<ActionResult<ApiResponce<WorkOrderDto>>> Assign(int id, AssignCrewDto dto)
    {
        var order = await Orders().FirstOrDefaultAsync(w => w.Id == id);
        if (order == null)
            return NotFound(ApiResponce<WorkOrderDto>.Fail("Заявка не найдена", "NOT_FOUND"));
        if (order.Status != "создана")
            return Conflict(ApiResponce<WorkOrderDto>.Fail("Назначить можно только созданную заявку", "CONFLICT"));

        var crew = await _context.RepairCrews.FindAsync(dto.RepairCrewId);
        if (crew == null)
            return BadRequest(ApiResponce<WorkOrderDto>.Fail("Бригада не найдена", "VALIDATION_ERROR"));

        var busy = await _context.WorkOrders.AnyAsync(w =>
            w.Id != id && w.RepairCrewsId == dto.RepairCrewId
            && (w.Status == "назначена" || w.Status == "в работе" || w.Status == "ожидает материалов")
            && w.PlannedDateStart < order.PlannedDateEnd && w.PlannedDateEnd > order.PlannedDateStart);
        if (busy)
            return Conflict(ApiResponce<WorkOrderDto>.Fail("Бригада занята на эти даты", "CONFLICT"));
        var old = order.Status;
        order.RepairCrews = crew;
        order.Status = "назначена";
        Log(order.Id, "изменение статуса", old, order.Status);
        await _context.SaveChangesAsync();
        return Ok(ApiResponce<WorkOrderDto>.Ok(ToDto(order), "Бригада назначена"));
    }

    [Authorize(Roles = "инженер, мастер, администратор")]
    [HttpPut("{id:int}/start")]
    public async Task<ActionResult<ApiResponce<WorkOrderDto>>> Start(int id)
    {
        var order = await Orders().FirstOrDefaultAsync(w => w.Id == id);
        if (order == null)
            return NotFound(ApiResponce<WorkOrderDto>.Fail("Заявка не найдена", "NOT_FOUND"));
        if (order.Status != "назначена")
            return Conflict(ApiResponce<WorkOrderDto>.Fail("Начать можно только назначенную заявку", "CONFLICT"));
        var old = order.Status;
        order.Status = "в работе";
        order.FactDateStart = DateTime.Now;
        Log(order.Id, "изменение статуса", old, order.Status);
        if (order.Equipment != null)
            ChangeEquipmentStatus(order.Equipment, "в ремонте");
        await _context.SaveChangesAsync();
        return Ok(ApiResponce<WorkOrderDto>.Ok(ToDto(order), "Работа начата"));
    }

  [Authorize(Roles = "инженер, член бригады, мастер, администратор")]
[HttpPut("{id:int}/complete")]
public async Task<ActionResult<ApiResponce<WorkOrderDto>>> Complete(int id, CompleteWorkOrderDto dto)
{
    var order = await Orders().FirstOrDefaultAsync(w => w.Id == id);
    if (order == null)
        return NotFound(ApiResponce<WorkOrderDto>.Fail("Заявка не найдена", "NOT_FOUND"));
    if (order.Status != "в работе")
        return Conflict(ApiResponce<WorkOrderDto>.Fail("Завершить можно только заявку «в работе»", "CONFLICT"));
    if (string.IsNullOrWhiteSpace(dto.Report))
        return BadRequest(ApiResponce<WorkOrderDto>.Fail("Укажите отчёт о выполненных работах", "VALIDATION_ERROR"));

    var materials = dto.Materials ?? new();
    if (materials.Count > 0 && User.IsInRole("инженер"))
        return StatusCode(403, ApiResponce<WorkOrderDto>.Fail("У инженера нет права списывать материалы", "FORBIDDEN"));

    foreach (var item in materials)
    {
        if (item.Quantity <= 0)
            return BadRequest(ApiResponce<WorkOrderDto>.Fail("Количество должно быть больше нуля", "VALIDATION_ERROR"));

        var material = await _context.Materials.FindAsync(item.MaterialId);
        if (material == null)
            return BadRequest(ApiResponce<WorkOrderDto>.Fail($"Материал {item.MaterialId} не найден", "VALIDATION_ERROR"));

        if (material.Stock < item.Quantity)
            return Conflict(ApiResponce<WorkOrderDto>.Fail(
                $"Недостаточно материала «{material.Name}»: на складе {material.Stock}, нужно {item.Quantity}", "CONFLICT"));

        material.Stock -= item.Quantity;
        _context.WorkOrderMaterials.Add(new WorkOrderMaterial
        {
            WorkOrderId = order.Id,
            MaterialId = material.Id,
            Quantity = item.Quantity,
            UnitPrice = material.Price,
            WriteOffDate = DateTime.Now
        });
    }

    var old = order.Status;
    order.Status = "выполнена";
    order.FactDateEnd = DateTime.Now;
    order.Report = dto.Report;
    Log(order.Id, "изменение статуса", old, order.Status);
    var otherActive = await _context.WorkOrders.AnyAsync(w =>
        w.EquipmentId == order.EquipmentId && w.Id != order.Id && w.Status == "в работе");
    if (!otherActive && order.Equipment != null)
        ChangeEquipmentStatus(order.Equipment, "в работе");
    await _context.SaveChangesAsync();

    return Ok(ApiResponce<WorkOrderDto>.Ok(ToDto(order), "Заявка выполнена"));
}

    [Authorize(Roles = "мастер, администратор")]
    [HttpPut("{id:int}/close")]
    public async Task<ActionResult<ApiResponce<WorkOrderDto>>> Close(int id)
    {
        var order = await Orders().FirstOrDefaultAsync(w => w.Id == id);
        if (order == null)
            return NotFound(ApiResponce<WorkOrderDto>.Fail("Заявка не найдена", "NOT_FOUND"));
        if (order.Status != "выполнена")
            return Conflict(ApiResponce<WorkOrderDto>.Fail("Закрыть можно только выполненную заявку", "CONFLICT"));
        var old = order.Status;
        order.Status = "закрыта";
        Log(order.Id, "изменение статуса", old, order.Status);
        if (order.PlanScheduleId is int sid)
        {
            var schedule = await _context.PlanSchedules.FindAsync(sid);
            if (schedule != null)
            {
                schedule.Status = "выполнено";
                schedule.FactCompletionDate = DateOnly.FromDateTime(order.FactDateEnd ?? DateTime.Now);
            }
        }
        await _context.SaveChangesAsync();
        return Ok(ApiResponce<WorkOrderDto>.Ok(ToDto(order), "Заявка закрыта"));
    }

    [Authorize(Roles = "инженер, мастер, администратор")]
    [HttpPut("{id:int}/cancel")]
    public async Task<ActionResult<ApiResponce<WorkOrderDto>>> Cancel(int id, CancelWorkOrderDto dto)
    {
        var order = await Orders().FirstOrDefaultAsync(w => w.Id == id);
        if (order == null)
            return NotFound(ApiResponce<WorkOrderDto>.Fail("Заявка не найдена", "NOT_FOUND"));
        if (order.Status != "создана" && order.Status != "назначена")
            return Conflict(ApiResponce<WorkOrderDto>.Fail("Отменить можно только заявку, работы по которой не начаты", "CONFLICT"));
        if (string.IsNullOrWhiteSpace(dto.Reason))
            return BadRequest(ApiResponce<WorkOrderDto>.Fail("Укажите причину отмены", "VALIDATION_ERROR"));
        var old = order.Status;
        order.Status = "отменена";
        order.ReasonRefusal = dto.Reason;
        Log(order.Id, "изменение статуса", old, order.Status);
        await _context.SaveChangesAsync();
        return Ok(ApiResponce<WorkOrderDto>.Ok(ToDto(order), "Заявка отменена"));
    }
}