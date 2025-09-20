using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SalonBookingAPI.Data;
using SalonBookingAPI.DTOs;
using SalonBookingAPI.Helpers;
using SalonBookingAPI.Models;
using SalonBookingAPI.Services;

namespace SalonBookingAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class AppointmentController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IEmailService _emailService;
        private readonly ILogger<AppointmentController> _logger;

        public AppointmentController(AppDbContext context, IEmailService emailService, ILogger<AppointmentController> logger)
        {
            _context = context;
            _emailService = emailService;
            _logger = logger;
        }

        [HttpPost("book")]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> BookAppointment([FromBody] BookAppointmentRequest request)
        {
            try
            {
                var customerId = ClaimHelper.GetUserId(User);

                // Validate appointment date
                if (request.AppointmentDate.Date < DateTime.Today)
                {
                    return BadRequest(new { Message = "Cannot book appointments for past dates" });
                }

                // Check if salon exists and is approved
                var salon = await _context.Salons
                    .Include(s => s.User)
                    .FirstOrDefaultAsync(s => s.Id == request.SalonId && s.User.IsApproved);

                if (salon == null)
                {
                    return BadRequest(new { Message = "Salon not found or not approved" });
                }

                // Check if service exists
                var service = await _context.SalonServices
                    .FirstOrDefaultAsync(s => s.Id == request.ServiceId && s.SalonId == request.SalonId && s.IsActive);

                if (service == null)
                {
                    return BadRequest(new { Message = "Service not found or not available" });
                }

                // Check if time slot is available
                var existingAppointment = await _context.Appointments
                    .FirstOrDefaultAsync(a => a.SalonId == request.SalonId &&
                                           a.AppointmentDate.Date == request.AppointmentDate.Date &&
                                           a.TimeSlot == request.TimeSlot &&
                                           a.Status != "Cancelled");

                if (existingAppointment != null)
                {
                    return BadRequest(new { Message = $"Time slot {request.TimeSlot} is already booked" });
                }

                // Create appointment
                var appointment = new Appointment
                {
                    CustomerId = customerId,
                    CustomerName = request.CustomerName,
                    CustomerEmail = request.CustomerEmail,
                    CustomerPhone = request.CustomerPhone,
                    SalonId = request.SalonId,
                    ServiceId = request.ServiceId,
                    ServiceName = service.Name,
                    ServicePrice = service.Price,
                    AppointmentDate = request.AppointmentDate,
                    TimeSlot = request.TimeSlot,
                    Status = "Confirmed",
                    Notes = request.Notes,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Appointments.Add(appointment);
                await _context.SaveChangesAsync();

                // Send confirmation email with salon details
                await _emailService.SendAppointmentConfirmationAsync(
                    appointment.CustomerEmail,
                    appointment.CustomerName,
                    appointment.AppointmentDate,
                    appointment.TimeSlot,
                    appointment.ServiceName,
                    appointment.ServicePrice,
                    salon.Name,
                    salon.Address
                );

                _logger.LogInformation($"Appointment booked: {appointment.CustomerEmail} at {salon.Name}");

                return Ok(new
                {
                    Message = "Appointment booked successfully! Confirmation email sent.",
                    Appointment = new AppointmentResponse
                    {
                        Id = appointment.Id,
                        CustomerName = appointment.CustomerName,
                        CustomerEmail = appointment.CustomerEmail,
                        CustomerPhone = appointment.CustomerPhone,
                        SalonName = salon.Name,
                        SalonAddress = salon.Address,
                        ServiceName = appointment.ServiceName,
                        ServicePrice = appointment.ServicePrice,
                        AppointmentDate = appointment.AppointmentDate,
                        TimeSlot = appointment.TimeSlot,
                        Status = appointment.Status,
                        Notes = appointment.Notes,
                        CreatedAt = appointment.CreatedAt
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Book appointment error: {ex.Message}");
                return StatusCode(500, new { Message = "An error occurred while booking the appointment" });
            }
        }

        [HttpPut("{id}/cancel")]
        public async Task<IActionResult> CancelAppointment(int id)
        {
            try
            {
                var userId = ClaimHelper.GetUserId(User);
                var userRole = ClaimHelper.GetUserRole(User);

                var appointment = await _context.Appointments
                    .FirstOrDefaultAsync(a => a.Id == id);

                if (appointment == null)
                {
                    return NotFound(new { Message = "Appointment not found" });
                }

                // Check if user has permission to cancel
                bool canCancel = false;
                if (userRole == "Customer" && appointment.CustomerId == userId)
                {
                    canCancel = true;
                }
                else if (userRole == "Salon")
                {
                    var salonId = ClaimHelper.GetSalonId(User);
                    if (salonId.HasValue && appointment.SalonId == salonId.Value)
                    {
                        canCancel = true;
                    }
                }
                else if (userRole == "Admin")
                {
                    canCancel = true;
                }

                if (!canCancel)
                {
                    return Forbid("You don't have permission to cancel this appointment");
                }

                appointment.Status = "Cancelled";
                await _context.SaveChangesAsync();

                _logger.LogInformation($"Appointment {id} cancelled by {userRole} user {userId}");

                return Ok(new { Message = "Appointment cancelled successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Cancel appointment error: {ex.Message}");
                return StatusCode(500, new { Message = "An error occurred while cancelling the appointment" });
            }
        }

        [HttpPut("{id}/complete")]
        [Authorize(Roles = "Salon")]
        public async Task<IActionResult> CompleteAppointment(int id)
        {
            try
            {
                var salonId = ClaimHelper.GetSalonId(User);
                if (!salonId.HasValue)
                {
                    return BadRequest(new { Message = "Salon ID not found" });
                }

                var appointment = await _context.Appointments
                    .FirstOrDefaultAsync(a => a.Id == id && a.SalonId == salonId.Value);

                if (appointment == null)
                {
                    return NotFound(new { Message = "Appointment not found" });
                }

                appointment.Status = "Completed";
                await _context.SaveChangesAsync();

                return Ok(new { Message = "Appointment marked as completed" });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Complete appointment error: {ex.Message}");
                return StatusCode(500, new { Message = "An error occurred while completing the appointment" });
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetAppointment(int id)
        {
            try
            {
                var userId = ClaimHelper.GetUserId(User);
                var userRole = ClaimHelper.GetUserRole(User);

                var appointment = await _context.Appointments
                    .Include(a => a.Salon)
                    .Include(a => a.Service)
                    .Include(a => a.Customer)
                    .FirstOrDefaultAsync(a => a.Id == id);

                if (appointment == null)
                {
                    return NotFound(new { Message = "Appointment not found" });
                }

                // Check if user has permission to view
                bool canView = false;
                if (userRole == "Customer" && appointment.CustomerId == userId)
                {
                    canView = true;
                }
                else if (userRole == "Salon")
                {
                    var salonId = ClaimHelper.GetSalonId(User);
                    if (salonId.HasValue && appointment.SalonId == salonId.Value)
                    {
                        canView = true;
                    }
                }
                else if (userRole == "Admin")
                {
                    canView = true;
                }

                if (!canView)
                {
                    return Forbid("You don't have permission to view this appointment");
                }

                return Ok(new AppointmentResponse
                {
                    Id = appointment.Id,
                    CustomerName = appointment.CustomerName,
                    CustomerEmail = appointment.CustomerEmail,
                    CustomerPhone = appointment.CustomerPhone,
                    SalonName = appointment.Salon.Name,
                    SalonAddress = appointment.Salon.Address,
                    ServiceName = appointment.ServiceName,
                    ServicePrice = appointment.ServicePrice,
                    AppointmentDate = appointment.AppointmentDate,
                    TimeSlot = appointment.TimeSlot,
                    Status = appointment.Status,
                    Notes = appointment.Notes,
                    CreatedAt = appointment.CreatedAt
                });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Get appointment error: {ex.Message}");
                return StatusCode(500, new { Message = "An error occurred while fetching the appointment" });
            }
        }
    }
}
