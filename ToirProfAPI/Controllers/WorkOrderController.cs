using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ToirProfAPI.Dtos;
using ToirProfAPI.Models;

namespace ToirProfAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class WorkOrderController : ControllerBase
    {
        private static readonly string[] Types = { "плановая", "аварийная", "текущая" };
        private static readonly string[] Priorities = { "низкий", "средний", "высокий", "критический" };

        private readonly ToirProfContext _context;

        public WorkOrderController(ToirProfContext context)
        {
            _context = context;
        }

        private int? CurrentUserId =>
            int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;

     
        private IQueryable<WorkOrderDto> Project(IQueryable<WorkOrder> q) =>
            q.Select(w => new WorkOrderDto
            {
                Id = w.Id,
                Number = w.Number,
                Type = w.Type,
                Priority = w.Priority,
                Description = w.Description,
                EquipmentId = w.EquipmentId,
                EquipmentName = _context.Equipments
                    .Where(e => e.Id == w.EquipmentId)
                    .Select(e => e.Name)
                    .FirstOrDefault(),
                Status = w.Status,
                DateCreate = w.DateCreate,
                PlannedDateStart = w.PlannedDateStart,
                PlannedDateEnd = w.PlannedDateEnd
            });


        [HttpGet]
        public async Task<ActionResult<ApiResponce<object>>> GetWorkOrders(
            string? status, string? priority, string? type, int? equipmentId,
            DateTime? createdFrom, DateTime? createdTo,
            int page = 1, int pageSize = 25)
        {
            if (page < 1 || pageSize < 1 || pageSize > 100)
                return BadRequest(ApiResponce<object>.Fail("Некорректные параметры пагинации", "VALIDATION_ERROR"));

            var q = _context.WorkOrders.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(status)) q = q.Where(w => w.Status == status);
            if (!string.IsNullOrWhiteSpace(priority)) q = q.Where(w => w.Priority == priority);
            if (!string.IsNullOrWhiteSpace(type)) q = q.Where(w => w.Type == type);
            if (equipmentId.HasValue) q = q.Where(w => w.EquipmentId == equipmentId);
            if (createdFrom.HasValue) q = q.Where(w => w.DateCreate >= createdFrom);
            if (createdTo.HasValue) q = q.Where(w => w.DateCreate <= createdTo);

          

            var total = await q.CountAsync();
            var items = await Project(q.OrderByDescending(w => w.DateCreate))
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return Ok(ApiResponce<object>.Ok(new { total, page, pageSize, items }));
        }

        // GET: api/WorkOrder/5
        [HttpGet("{id:int}")]
        public async Task<ActionResult<ApiResponce<WorkOrderDto>>> GetWorkOrder(int id)
        {
            var order = await Project(_context.WorkOrders.AsNoTracking().Where(w => w.Id == id))
                .FirstOrDefaultAsync();

            if (order == null)
                return NotFound(ApiResponce<WorkOrderDto>.Fail("Заявка не найдена", "NOT_FOUND"));

       
            return Ok(ApiResponce<WorkOrderDto>.Ok(order));
        }

     
        [Authorize(Roles = "инженер, мастер, администратор")]
        [HttpPut("{id:int}")]
        public async Task<ActionResult<ApiResponce<WorkOrderDto>>> PutWorkOrder(int id, UpdateWorkOrderDto dto)
        {
            var order = await _context.WorkOrders.FindAsync(id);
            if (order == null)
                return NotFound(ApiResponce<WorkOrderDto>.Fail("Заявка не найдена", "NOT_FOUND"));

            if (order.Status == "закрыта" || order.Status == "отменена" || order.Status == "выполнена")
                return Conflict(ApiResponce<WorkOrderDto>.Fail(
                    "Заявку в этом статусе изменять нельзя", "CONFLICT"));

            if (string.IsNullOrWhiteSpace(dto.Description))
                return BadRequest(ApiResponce<WorkOrderDto>.Fail("Поле «описание» не может быть пустым", "VALIDATION_ERROR"));
            if (!Priorities.Contains(dto.Priority))
                return BadRequest(ApiResponce<WorkOrderDto>.Fail("Недопустимый приоритет", "VALIDATION_ERROR"));
            if (dto.PlannedDateEnd <= dto.PlannedDateStart)
                return BadRequest(ApiResponce<WorkOrderDto>.Fail(
                    "Плановая дата окончания должна быть позже плановой даты начала", "VALIDATION_ERROR"));
            if (dto.PlannedDateStart < order.DateCreate)
                return BadRequest(ApiResponce<WorkOrderDto>.Fail(
                    "Плановая дата начала не может быть раньше даты создания заявки", "VALIDATION_ERROR"));

        

            order.Description = dto.Description;
            order.Priority = dto.Priority;
            order.PlannedDateStart = dto.PlannedDateStart;
            order.PlannedDateEnd = dto.PlannedDateEnd;

            await _context.SaveChangesAsync();
           

            var result = await Project(_context.WorkOrders.AsNoTracking().Where(w => w.Id == id)).FirstAsync();
            return Ok(ApiResponce<WorkOrderDto>.Ok(result, "Заявка обновлена"));
        }

        // POST: api/WorkOrder
        [Authorize(Roles = "инженер, мастер, администратор")]
        [HttpPost]
        public async Task<ActionResult<ApiResponce<WorkOrderDto>>> CreateWorkOrder(CreateWorkOrderDto dto)
        {
            var now = DateTime.Now;

            if (string.IsNullOrWhiteSpace(dto.Description))
                return BadRequest(ApiResponce<WorkOrderDto>.Fail("Поле «описание» не может быть пустым", "VALIDATION_ERROR"));
            if (!Types.Contains(dto.Type))
                return BadRequest(ApiResponce<WorkOrderDto>.Fail("Недопустимый тип заявки", "VALIDATION_ERROR"));
            if (!Priorities.Contains(dto.Priority))
                return BadRequest(ApiResponce<WorkOrderDto>.Fail("Недопустимый приоритет", "VALIDATION_ERROR"));
            if (dto.Type == "аварийная" && string.IsNullOrWhiteSpace(dto.Reason))
                return BadRequest(ApiResponce<WorkOrderDto>.Fail("Причина обязательна для аварийных заявок", "VALIDATION_ERROR"));
            if (dto.PlannedDateStart < now)
                return BadRequest(ApiResponce<WorkOrderDto>.Fail("Плановая дата начала не может быть в прошлом", "VALIDATION_ERROR"));
            if (dto.PlannedDateEnd <= dto.PlannedDateStart)
                return BadRequest(ApiResponce<WorkOrderDto>.Fail(
                    "Плановая дата окончания должна быть позже плановой даты начала", "VALIDATION_ERROR"));

            var equipment = await _context.Equipments.FindAsync(dto.EquipmentId);
            if (equipment == null)
                return NotFound(ApiResponce<WorkOrderDto>.Fail("Оборудование не найдено", "NOT_FOUND"));
            if (equipment.Status == "выведено из эксплуатации")
                return BadRequest(ApiResponce<WorkOrderDto>.Fail("Оборудование выведено из эксплуатации", "VALIDATION_ERROR"));
            

            var year = now.Year;
            WorkOrder order = null!;

       
            for (var attempt = 0; attempt < 3; attempt++)
            {
                var prefix = $"Z-{year}-";
                var last = await _context.WorkOrders
                    .Where(w => w.Number.StartsWith(prefix))
                    .OrderByDescending(w => w.Number)
                    .Select(w => w.Number)
                    .FirstOrDefaultAsync();
                var next = last != null && int.TryParse(last.Substring(prefix.Length), out var n) ? n + 1 : 1;

                order = new WorkOrder
                {
                    Number = $"{prefix}{next:D4}",
                    Type = dto.Type,
                    Priority = dto.Priority,
                    Description = dto.Type == "аварийная" ? $"{dto.Description}. Причина: {dto.Reason}" : dto.Description,
                    ReasonRefusal = "",
                    EquipmentId = dto.EquipmentId,
                    CreatedBy = CurrentUserId,
                    Status = "создана",
                    DateCreate = now,
                    PlannedDateStart = dto.PlannedDateStart,
                    PlannedDateEnd = dto.PlannedDateEnd
                };

                _context.WorkOrders.Add(order);
                try
                {
                    await _context.SaveChangesAsync();
                    break;
                }
                catch (DbUpdateException) when (attempt < 2)
                {
                    _context.Entry(order).State = EntityState.Detached; 
                }
            }

            

            var result = new WorkOrderDto
            {
                Id = order.Id,
                Number = order.Number,
                Type = order.Type,
                Priority = order.Priority,
                Description = order.Description,
                EquipmentId = order.EquipmentId,
                EquipmentName = equipment.Name,
                Status = order.Status,
                DateCreate = order.DateCreate,
                PlannedDateStart = order.PlannedDateStart,
                PlannedDateEnd = order.PlannedDateEnd
            };

            return CreatedAtAction(nameof(GetWorkOrder), new { id = order.Id },
                ApiResponce<WorkOrderDto>.Ok(result, "Заявка создана"));
        }

        
        [Authorize(Roles = "инженер, мастер, администратор")]
        [HttpDelete("{id:int}")]
        public async Task<ActionResult<ApiResponce<object>>> DeleteWorkOrder(int id)
        {
            var order = await _context.WorkOrders.FindAsync(id);
            if (order == null)
                return NotFound(ApiResponce<object>.Fail("Заявка не найдена", "NOT_FOUND"));

            if (order.Status != "создана")
                return Conflict(ApiResponce<object>.Fail(
                    "Удалить можно только заявку в статусе «создана»", "CONFLICT"));

            _context.WorkOrders.Remove(order); 
            await _context.SaveChangesAsync();

            return Ok(ApiResponce<object>.Ok(null!, "Заявка удалена"));
        }
    }
    
    public class UpdateWorkOrderDto
    {
        public string Description { get; set; } = "";
        public string Priority { get; set; } = "";
        public DateTime PlannedDateStart { get; set; }
        public DateTime PlannedDateEnd { get; set; }
    }
}