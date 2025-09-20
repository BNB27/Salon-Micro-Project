using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SalonBookingAPI.Data;
using SalonBookingAPI.DTOs;
using SalonBookingAPI.Helpers;
using SalonBookingAPI.Models;

namespace SalonBookingAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Salon")]
    public class SalonController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ILogger<SalonController> _logger;

        public SalonController(AppDbContext context, ILogger<SalonController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpPost("add-service")]
        public async Task<IActionResult> AddService([FromBody] CreateServiceRequest request)
        {
            try
            {
                var salonId = ClaimHelper.GetSalonId(User);
                if (!salonId.HasValue)
                {
                    return BadRequest(new { Message = "Salon ID not found" });
                }

                var service = new SalonService
                {
                    SalonId = salonId.Value,
                    Name = request.Name,
                    Description = request.Description,
                    Price = request.Price,
                    Duration = request.Duration,
                    Category = request.Category,
                    IsActive = true
                };

                _context.SalonServices.Add(service);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"Service added: {service.Name} by salon {salonId}");
                return Ok(new { Message = "Service added successfully", Service = service });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Add service error: {ex.Message}");
                return StatusCode(500, new { Message = "An error occurred while adding service" });
            }
        }

        [HttpGet("my-services")]
        public async Task<IActionResult> GetMyServices()
        {
            try
            {
                var salonId = ClaimHelper.GetSalonId(User);
                if (!salonId.HasValue)
                {
                    return BadRequest(new { Message = "Salon ID not found" });
                }

                var services = await _context.SalonServices
                    .Where(s => s.SalonId == salonId.Value)
                    .ToListAsync();

                return Ok(new { Count = services.Count, Services = services });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Get salon services error: {ex.Message}");
                return StatusCode(500, new { Message = "An error occurred while fetching services" });
            }
        }

        [HttpPost("set-working-hours")]
        public async Task<IActionResult> SetWorkingHours([FromBody] List<CreateWorkingHoursRequest> requests)
        {
            try
            {
                var salonId = ClaimHelper.GetSalonId(User);
                if (!salonId.HasValue)
                {
                    return BadRequest(new { Message = "Salon ID not found" });
                }

                // Remove existing working hours
                var existingHours = await _context.WorkingHours.Where(w => w.SalonId == salonId.Value).ToListAsync();
                _context.WorkingHours.RemoveRange(existingHours);

                // Add new working hours
                foreach (var request in requests)
                {
                    var workingHours = new WorkingHours
                    {
                        SalonId = salonId.Value,
                        DayOfWeek = request.DayOfWeek,
                        OpenTime = request.OpenTime,
                        CloseTime = request.CloseTime,
                        IsClosed = request.IsClosed
                    };

                    _context.WorkingHours.Add(workingHours);
                }

                await _context.SaveChangesAsync();

                _logger.LogInformation($"Working hours updated for salon {salonId}");
                return Ok(new { Message = "Working hours updated successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Set working hours error: {ex.Message}");
                return StatusCode(500, new { Message = "An error occurred while updating working hours" });
            }
        }

        [HttpGet("my-appointments")]
        public async Task<IActionResult> GetMyAppointments()
        {
            try
            {
                var salonId = ClaimHelper.GetSalonId(User);
                if (!salonId.HasValue)
                {
                    return BadRequest(new { Message = "Salon ID not found" });
                }

                var appointments = await _context.Appointments
                    .Include(a => a.Customer)
                    .Include(a => a.Service)
                    .Where(a => a.SalonId == salonId.Value)
                    .OrderByDescending(a => a.AppointmentDate)
                    .ThenBy(a => a.TimeSlot)
                    .Select(a => new AppointmentResponse
                    {
                        Id = a.Id,
                        CustomerName = a.CustomerName,
                        CustomerEmail = a.CustomerEmail,
                        CustomerPhone = a.CustomerPhone,
                        ServiceName = a.ServiceName,
                        ServicePrice = a.ServicePrice,
                        AppointmentDate = a.AppointmentDate,
                        TimeSlot = a.TimeSlot,
                        Status = a.Status,
                        Notes = a.Notes,
                        CreatedAt = a.CreatedAt
                    })
                    .ToListAsync();

                return Ok(new { Count = appointments.Count, Appointments = appointments });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Get salon appointments error: {ex.Message}");
                return StatusCode(500, new { Message = "An error occurred while fetching appointments" });
            }
        }

        [HttpPut("service/{id}")]
        public async Task<IActionResult> UpdateService(int id, [FromBody] CreateServiceRequest request)
        {
            try
            {
                var salonId = ClaimHelper.GetSalonId(User);
                if (!salonId.HasValue)
                {
                    return BadRequest(new { Message = "Salon ID not found" });
                }

                var service = await _context.SalonServices
                    .FirstOrDefaultAsync(s => s.Id == id && s.SalonId == salonId.Value);

                if (service == null)
                {
                    return NotFound(new { Message = "Service not found" });
                }

                service.Name = request.Name;
                service.Description = request.Description;
                service.Price = request.Price;
                service.Duration = request.Duration;
                service.Category = request.Category;

                await _context.SaveChangesAsync();

                return Ok(new { Message = "Service updated successfully", Service = service });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Update service error: {ex.Message}");
                return StatusCode(500, new { Message = "An error occurred while updating service" });
            }
        }

        [HttpDelete("service/{id}")]
        public async Task<IActionResult> DeleteService(int id)
        {
            try
            {
                var salonId = ClaimHelper.GetSalonId(User);
                if (!salonId.HasValue)
                {
                    return BadRequest(new { Message = "Salon ID not found" });
                }

                var service = await _context.SalonServices
                    .FirstOrDefaultAsync(s => s.Id == id && s.SalonId == salonId.Value);

                if (service == null)
                {
                    return NotFound(new { Message = "Service not found" });
                }

                _context.SalonServices.Remove(service);
                await _context.SaveChangesAsync();

                return Ok(new { Message = "Service deleted successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Delete service error: {ex.Message}");
                return StatusCode(500, new { Message = "An error occurred while deleting service" });
            }
        }

        // Added endpoint: Get approved salons
        [HttpGet("approved-salons")]
        public async Task<IActionResult> GetApprovedSalons()
        {
            try
            {
                var salons = await _context.Salons
                    .Include(s => s.User)
                    .Where(s => s.User.IsApproved)
                    .Select(s => new
                    {
                        s.Id,
                        s.Name,
                        s.Address,
                        s.Phone,
                        OwnerName = s.User.Name,
                        OwnerEmail = s.User.Email,
                        s.CreatedAt
                    })
                    .ToListAsync();

                return Ok(new { Count = salons.Count, Salons = salons });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Get approved salons error: {ex.Message}");
                return StatusCode(500, new { Message = "An error occurred while fetching approved salons" });
            }
        }
    }
}
