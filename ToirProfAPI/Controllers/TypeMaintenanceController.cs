using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.EntityFrameworkCore;
using ToirProfAPI.Dtos;
using ToirProfAPI.Models;

namespace ToirProfAPI.Controllers
{
    [Route("api/[controller]")]
    [Authorize]
    [ApiController]
    public class TypeMaintenanceController : ControllerBase
    {
        private readonly ToirProfContext _context;

        public TypeMaintenanceController(ToirProfContext context)
        {
            _context = context;
        }

        // GET: api/TypeMaintenance
        [Authorize]
        [HttpGet]
        public async Task<ActionResult<ApiResponce<List<TypeMaintenanceDto>>>> GetTypeMaintenances(bool onlyActive = false)
        {
            var query = _context.TypeMaintenances.AsQueryable();
            if (onlyActive)
                query = query.Where(t=> t.IsActive == true);
            
            var types = await query.Select(t => new TypeMaintenanceDto
            {
                Id = t.Id,
                Code = t.Code,
                Name = t.Name,
                Description = t.Description,
                PeriodDay = t.PeriodDay,
                PlanTimeInHours = t.PlanTimeInHours,
                StopEquipment = t.StopEquiment ?? false,
                IsActive = t.IsActive ?? false,
            })
            .ToListAsync();
            return Ok(ApiResponce<List<TypeMaintenanceDto>>.Ok(types));
    
        }

        // GET: api/TypeMaintenance/5
        [HttpGet("{id:int}")]
        public async Task<ActionResult<ApiResponce<TypeMaintenanceDto>>> GetTypeMaintenance(int id)
        {
            var type = await _context.TypeMaintenances
                .Where(t => t.Id == id)
                .Select(t => new TypeMaintenanceDto
                {
                    Id = t.Id,
                    Code = t.Code,
                    Name = t.Name,
                    Description = t.Description,
                    PeriodDay = t.PeriodDay,
                    PlanTimeInHours = t.PlanTimeInHours,
                    StopEquipment = t.StopEquiment ?? false,
                    IsActive = t.IsActive ?? false

                })
                .FirstOrDefaultAsync();
            
            if (type == null)
                return NotFound(ApiResponce<TypeMaintenanceDto>.Fail("Вид ТО не найден", "NOT_FOUND"));
            return Ok(ApiResponce<TypeMaintenanceDto>.Ok(type));
        }

        // PUT: api/TypeMaintenance/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [Authorize(Roles = "инженер, администратор")]
        [HttpPut("{id:int}")]
        public async Task<ActionResult<ApiResponce<TypeMaintenanceDto>>> UpdaateTypeMaintenance(int id, CreateTypeMaintenanceDto dto)
        {
          var type = await _context.TypeMaintenances.FindAsync(id);
          if (type == null)
              return NotFound(ApiResponce<TypeMaintenanceDto>.Fail("Вид ТО не найден", "NOT_FOUND"));
          if (string.IsNullOrWhiteSpace(dto.Name))
              return BadRequest(
                  ApiResponce<TypeMaintenanceDto>.Fail("Название не можеет быть пустым", "VALIDATION_ERROR"));
          if(dto.PeriodDay <= 0 || dto.PlanTimeInHours <= 0)
              return BadRequest(ApiResponce<TypeMaintenanceDto>.Fail("Периодичность и длительность должны быть больше нуля", "VALIDATION_ERROR"));
          if (!string.IsNullOrWhiteSpace(dto.Code) &&
              await _context.TypeMaintenances.AnyAsync(t => t.Code == dto.Code && t.Id != id))
              return Conflict(ApiResponce<TypeMaintenanceDto>.Fail("Код ужже используется", "CONFLICT"));
          type.Code = dto.Code;
          type.Name = dto.Name;
          type.Description = dto.Description;
          type.PeriodDay = dto.PeriodDay;
          type.PlanTimeInHours = dto.PlanTimeInHours;
          type.StopEquiment = dto.StopEquipment;
          await _context.SaveChangesAsync();

          var result = new TypeMaintenanceDto
          {
              Id = type.Id, Code = type.Code, Name = type.Name, Description = type.Description,
              PeriodDay = type.PeriodDay, PlanTimeInHours = type.PlanTimeInHours,
              StopEquipment = type.StopEquiment ?? false, IsActive = type.IsActive ?? false
          };
          return Ok(ApiResponce<TypeMaintenanceDto>.Ok(result, "Вид ТО обновлён"));
        }

        // POST: api/TypeMaintenance
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [Authorize(Roles = "инженер, администратор")]
        [HttpPost]
        public async Task<ActionResult<CreateTypeMaintenanceDto>> CreateTypeMaintenance(CreateTypeMaintenanceDto dto)
        {
            
            if(string.IsNullOrWhiteSpace(dto.Name))
                return BadRequest(ApiResponce<CreateTypeMaintenanceDto>.Fail("Недопустимое имя", "VALLIDATION_ERROR"));
            if (dto.PeriodDay <= 0 || dto.PlanTimeInHours <= 0)
                return BadRequest(ApiResponce<CreateTypeMaintenanceDto>.Fail(
                    "Периодичность и плановая длительность должны быть больше нуля", "VALLIDATION_ERROR"));
            if(!string.IsNullOrWhiteSpace(dto.Code) &&
                await _context.TypeMaintenances.AnyAsync(t => t.Code == dto.Code))
                return Conflict(ApiResponce<CreateTypeMaintenanceDto>.Fail("Код уже используется другим видом ТО", "CONFLICT"));

            var type = new TypeMaintenance()
            {
                Code = dto.Code,
                Name = dto.Name,
                Description = dto.Description,
                PeriodDay = dto.PeriodDay,
                PlanTimeInHours = dto.PlanTimeInHours,
                StopEquiment = dto.StopEquipment,
                IsActive = dto.IsActive 
            };
            
            _context.TypeMaintenances.Add(type);
            await _context.SaveChangesAsync();

            var result = new TypeMaintenanceDto()
            {
                Code = type.Code,
                Name = type.Name,
                Description = type.Description,
                PeriodDay = type.PeriodDay,
                PlanTimeInHours = type.PlanTimeInHours,
                StopEquipment = type.StopEquiment ?? false,
                IsActive = type.IsActive ?? false
            };
            
            return CreatedAtAction(nameof(GetTypeMaintenance), new { id = type.Id },
                ApiResponce<TypeMaintenanceDto>.Ok(result, "Вид ТО создан"));
            
        }

        // DELETE: api/TypeMaintenance/5
        [Authorize(Roles = "администратор, инженер")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTypeMaintenance(int id)
        {
            var typeMaintenance = await _context.TypeMaintenances.FindAsync(id);
            if (typeMaintenance == null)
            {
                return NotFound(ApiResponce<object>.Fail("ТО не найдено", "NOT_FOUND"));
            }

            if (typeMaintenance.IsActive == false)
            {
                return Conflict(ApiResponce<object>.Fail("ТО уже деактивировано", "CONFLICT"));
            }
            
            
            typeMaintenance.IsActive = false;
            await _context.SaveChangesAsync();
            
            if (await _context.PlanSchedules.AnyAsync(p => p.TypeMaintenanceId == id
                                                           && p.Status != "выполнено" && p.Status != "отменено"))
                return Conflict(ApiResponce<object>.Fail("Есть активные записи графика", "CONFLICT"));

            return Ok(ApiResponce<object>.Ok(null!, "ТО деактивировано" ));
        }

        private bool TypeMaintenanceExists(int id)
        {
            return _context.TypeMaintenances.Any(e => e.Id == id);
        }
    }
}
