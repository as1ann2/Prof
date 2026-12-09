using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ToirProfAPI.Dtos;
using ToirProfAPI.Models;
using ToirProfAPI.Services;

namespace ToirProfAPI.Controllers
{
    [Route("api/[controller]")]
    [Authorize]
    [ApiController]
    
    public class EquipmentsController : ControllerBase
    {
        private readonly ToirProfContext _context;

        public EquipmentsController(ToirProfContext context)
        {
            _context = context;
        }

        // GET: api/Equipments
        
        [HttpGet]
        public async Task<ActionResult<ApiResponce<List<EquipmnetDto>>>> GetEquipments(string? status, string? search, int? workshopId, string? model)
        {
            var query = _context.Equipments.AsQueryable();

            if (User.IsInRole("мастер"))
            {
                var ws = User.GetWorkshopId();
                query = query.Where(e => ws.HasValue && e.WorkshopId == ws);
            }
            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(e => EF.Functions.ILike(e.InventoryNumber, $"%{search}%")
                                         || EF.Functions.ILike(e.Name, $"%{search}%"));
            if (!string.IsNullOrWhiteSpace(model))
                query = query.Where(e => e.Model != null && EF.Functions.ILike(e.Model, $"%{model}%"));
            
            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(e => e.Status == status);   
            if (workshopId.HasValue)
                query = query.Where(e => e.WorkshopId == workshopId.Value);
            
            
            
            var equipments = await query
                .Select(e=> new EquipmnetDto
                {
                    Id = e.Id,
                    InventoreNumber = e.InventoryNumber,
                    Name = e.Name,
                    Model = e.Model,
                    Status = e.Status,
                    WorkshopName = e.Workshop !=null ? e.Workshop.Name : null,
                    WorkshopId = e.WorkshopId,
                    SerialNumber = e.SerialNumber,
                    Manufacturer = e.Manufacturer,
                    CommisioningDate = e.CommisioningDate,
                    AtWorkDate = e.AtWorkDate,
                })
                .ToListAsync();
            return Ok(ApiResponce<List<EquipmnetDto>>.Ok(equipments));
        }

        // GET: api/Equipments/5
        [HttpGet("{id:int}")]
        public async Task<ActionResult<ApiResponce<EquipmnetDto>>> GetEquipment(int id)
        {
            var equipment = await _context.Equipments
                .Where(e => e.Id == id)
                .Select(e=> new EquipmnetDto
                {
                    Id = e.Id,
                    InventoreNumber = e.InventoryNumber,
                    Name = e.Name,
                    Model = e.Model,
                    Status = e.Status,
                    WorkshopName = e.Workshop !=null ? e.Workshop.Name : null,
                    WorkshopId = e.WorkshopId,
                    SerialNumber = e.SerialNumber,
                    Manufacturer = e.Manufacturer,
                    CommisioningDate = e.CommisioningDate,
                    AtWorkDate = e.AtWorkDate,
                })
                .FirstOrDefaultAsync();

            if (equipment == null)
                return NotFound(ApiResponce<EquipmnetDto>.Fail("Оборудование не найдено", "NOT_FOUND"));
            return Ok(ApiResponce<EquipmnetDto>.Ok(equipment));
        }

        // PUT: api/Equipments/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [Authorize(Roles = "администратор, мастер")]
        [HttpPut("{id:int}")]
        public async Task<ActionResult<ApiResponce<EquipmnetDto>>> PutEquipment(int id, UpdateEquipmentDto dto)
        {
            var equipment = await _context.Equipments.FindAsync(id);
            if (equipment == null)
                return NotFound(ApiResponce<EquipmnetDto>.Fail("Оборудование не найдено", "NOT_FOUND"));
            if (User.IsInRole("мастер") && equipment.WorkshopId != User.GetWorkshopId())
                return StatusCode(403, ApiResponce<EquipmnetDto>.Fail("Нет доступа к оборудованию другого цеха", "FORBIDDEN"));
            if (equipment.Status == "выведено из эксплуатации")
                return Conflict(ApiResponce<EquipmnetDto>.Fail("Списанное оборудование нельзя изменять", "CONFLICT"));
            if (string.IsNullOrWhiteSpace(dto.Name))
                return BadRequest(ApiResponce<EquipmnetDto>.Fail("Название не может быть пустым", "VALIDATION_ERROR"));
            if (dto.WorkshopId.HasValue && !await _context.Workshops.AnyAsync(w => w.Id == dto.WorkshopId))
                return BadRequest(ApiResponce<EquipmnetDto>.Fail("Такой цех не существует", "VALIDATION_ERROR"));

            equipment.Name = dto.Name;
            equipment.Model = dto.Model;
            equipment.SerialNumber = dto.SerialNumber;
            equipment.Manufacturer = dto.Manufacturer;
            equipment.WorkshopId = dto.WorkshopId;
            equipment.LastUpdate = DateTime.Now;
            await _context.SaveChangesAsync();

            var workshopName = dto.WorkshopId.HasValue
                ? await _context.Workshops.Where(w => w.Id == dto.WorkshopId).Select(w => w.Name).FirstOrDefaultAsync()
                : null;

            var result = new EquipmnetDto
            {
                Id = equipment.Id,
                InventoreNumber = equipment.InventoryNumber,
                Name = equipment.Name,
                Model = equipment.Model,
                Status = equipment.Status,
                WorkshopName = workshopName
            };

            return Ok(ApiResponce<EquipmnetDto>.Ok(result, "Оборудование обновлено"));
        }

        // POST: api/Equipments
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [Authorize(Roles = "администратор, мастер")]
        [HttpPost]
        public async Task<ActionResult<ApiResponce<EquipmnetDto>>> CreateEquipment(CreateEquipmentDto dto)
        {
            if (User.IsInRole("мастер") && dto.WorkshopId != User.GetWorkshopId())
                return StatusCode(403, ApiResponce<EquipmnetDto>.Fail(
                    "Мастер может добавлять оборудование только в свой цех", "FORBIDDEN"));
           if (string.IsNullOrWhiteSpace(dto.InventoryNumber) || string.IsNullOrWhiteSpace(dto.Name))
               return BadRequest(ApiResponce<EquipmnetDto>.Fail("Заполните инвентарный номер и название", "VALIDATION_ERROR"));
           if (await _context.Equipments.AnyAsync(e => e.InventoryNumber == dto.InventoryNumber))
               return Conflict(ApiResponce<EquipmnetDto>.Fail("Инвентарный номер уже существует", "CONFLICT"));
           if (dto.AtWorkDate < dto.CommisioningDate)
               return BadRequest(ApiResponce<EquipmnetDto>.Fail("Дата ввода в работу  должна быть позже эксплуатоционного ввода", "VALIDATION_ERROR"));
           if (dto.AtWorkDate > DateOnly.FromDateTime(DateTime.Today))
               return BadRequest(ApiResponce<EquipmnetDto>.Fail("Дата работы не должна быть в будущем", "VALIDATION_ERROR"));
           if(dto.WorkshopId.HasValue && !await _context.Workshops.AnyAsync(w => w.Id == dto.WorkshopId))
               return BadRequest(ApiResponce<EquipmnetDto>.Fail("Такой цех не существует", "VALIDATION_ERROR"));
           var equipment = new Equipment
           {
               InventoryNumber = dto.InventoryNumber,
               Name = dto.Name,
               Model = dto.Model,
               SerialNumber = dto.SerialNumber,
               Manufacturer =  dto.Manufacturer,
               CommisioningDate = dto.CommisioningDate,
               AtWorkDate = dto.AtWorkDate,
               WorkshopId = dto.WorkshopId,
               Status = "в работе",
               CreateDate = DateTime.Now,
               LastUpdate =  DateTime.Now,
           };
           _context.Equipments.Add(equipment);
           await _context.SaveChangesAsync();
           var result = new EquipmnetDto
           {
               Id = equipment.Id,
               InventoreNumber = equipment.InventoryNumber,
               Name = equipment.Name,
               Model = equipment.Model,
               Status = equipment.Status,
               WorkshopName = equipment.WorkshopId.HasValue ? await _context.Workshops.Where(w => w.Id == equipment.WorkshopId).Select(w => w.Name).FirstOrDefaultAsync() : null,
           };
           
           return CreatedAtAction(nameof(GetEquipment), new { id = equipment.Id },
            ApiResponce<EquipmnetDto>.Ok(result, "Оборудование добавлено"));
        }

        // DELETE: api/Equipments/5
        [Authorize(Roles = "администратор, мастер")]
        [HttpDelete("{id:int}")]
        public async Task<ActionResult<ApiResponce<object>>> DeleteEquipment(int id)
        {
            var equipment = await _context.Equipments.FindAsync(id);
            if (equipment == null)
            {
                return NotFound(ApiResponce<object>.Fail("Оборудование не найдено", "NOT_FOUND"));
                
            }
            if (User.IsInRole("мастер") && equipment.WorkshopId != User.GetWorkshopId())
                return StatusCode(403, ApiResponce<object>.Fail("Нет доступа к оборудованию другого цеха", "FORBIDDEN"));
            if (equipment.Status == "выведено из эксплуатации")
                return Conflict(ApiResponce<object>.Fail("Оборудование уже выведено из эксплуатации", "CONFLICT"));
            var hasOpen = await _context.WorkOrders.AnyAsync(w => w.EquipmentId == id 
            && w.Status != "выполнена" && w.Status != "закрыта" && w.Status != "отменена");
            if (hasOpen)
                return Conflict(ApiResponce<object>.Fail("Есть незавершенные заявки на это оборудование", "CONFLICT"));
            var hasSchedule = await _context.PlanSchedules.AnyAsync(p => p.EquipmentId == id && p.Status != "выполнено" && p.Status != "отменено");
            if (hasSchedule)
                return Conflict(ApiResponce<object>.Fail("У оборудования есть активные записи графика ТО", "CONFLICT"));
            int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var userId);
            _context.HistoryEquipments.Add(new HistoryEquipment
            {
                EquipmentId = equipment.Id,
                OldStatus = equipment.Status,
                NewStatus = "выведено из эксплуатации",
                DateChange = DateTime.Now,
                UserId = userId
            });
            _context.OperationLogs.Add(new OperationLog
            {
                UserId = userId == 0 ? null : userId,
                TypeEntity = "оборудование",
                EntityId = equipment.Id,
                Action = "удаление",
                OldValue = equipment.InventoryNumber,
                NewValue = "выведено из эксплуатации",
                DateOperation = DateTime.Now
            });
            equipment.Status = "выведено из эксплуатации";
            equipment.Status = "выведено из эксплуатации";
            equipment.DecommisioningDate = DateOnly.FromDateTime(DateTime.Today);
            equipment.LastUpdate = DateTime.Now;
            await _context.SaveChangesAsync();
            return Ok(ApiResponce<object>.Ok(null!, "Оборудование выведено из эксплуатации"));
        }

        private bool EquipmentExists(int id)
        {
            return _context.Equipments.Any(e => e.Id == id);
        }
    }
}
