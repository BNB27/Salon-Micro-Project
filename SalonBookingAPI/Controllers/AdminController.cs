using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SalonBookingAPI.Data;
using SalonBookingAPI.DTOs;
using SalonBookingAPI.Helpers;
using SalonBookingAPI.Services;

namespace SalonBookingAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class AdminController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IEmailService _emailService;
        private readonly ILogger<AdminController> _logger;

        public AdminController(AppDbContext context, IEmailService emailService, ILogger<AdminController> logger)
        {
            _context = context;
            _emailService = emailService;
            _logger = logger;
        }

        [HttpGet("pending-salons")]
        public async Task<IActionResult> GetPendingSalons()
        {
            try
            {
                var pendingSalons = await _context.Salons
                    .Include(s => s.User)
                    .Where(s => !s.User.IsApproved)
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

                return Ok(new { Count = pendingSalons.Count, Salons = pendingSalons });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Get pending salons error: {ex.Message}");
                return StatusCode(500, new { Message = "An error occurred while fetching pending salons" });
            }
        }

        // Updated this method to accept salonId from URL and approval data from body except SalonId
        [HttpPost("approve-salon/{salonId}")]
        public async Task<IActionResult> ApproveSalon(int salonId, [FromBody] SalonApprovalRequest request)
        {
            try
            {
                var salon = await _context.Salons
                    .Include(s => s.User)
                    .FirstOrDefaultAsync(s => s.Id == salonId);

                if (salon == null)
                {
                    return NotFound(new { Message = "Salon not found" });
                }

                salon.User.IsApproved = request.IsApproved;
                await _context.SaveChangesAsync();

                // Send approval/rejection email
                await _emailService.SendSalonApprovalAsync(salon.User.Email, salon.Name, request.IsApproved, request.Reason);

                var message = request.IsApproved ? "Salon approved successfully" : "Salon rejected";
                _logger.LogInformation($"{message}: {salon.Name}");

                return Ok(new { Message = message });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Salon approval error: {ex.Message}");
                return StatusCode(500, new { Message = "An error occurred while processing salon approval" });
            }
        }

        [HttpGet("all-customers")]
        public async Task<IActionResult> GetAllCustomers()
        {
            try
            {
                var customers = await _context.Users
                    .Where(u => u.Role == "Customer")
                    .Select(u => new
                    {
                        u.Id,
                        u.Name,
                        u.Email,
                        u.CreatedAt,
                        AppointmentCount = u.CustomerAppointments.Count
                    })
                    .ToListAsync();

                return Ok(new { Count = customers.Count, Customers = customers });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Get customers error: {ex.Message}");
                return StatusCode(500, new { Message = "An error occurred while fetching customers" });
            }
        }

        [HttpGet("approved-salons")]
        public async Task<IActionResult> GetApprovedSalons()
        {
            try
            {
                var salons = await _context.Salons
                    .Include(s => s.User)
                    .Include(s => s.Services)
                    .Where(s => s.User.IsApproved)
                    .Select(s => new
                    {
                        s.Id,
                        s.Name,
                        s.Address,
                        s.Phone,
                        OwnerName = s.User.Name,
                        OwnerEmail = s.User.Email,
                        s.CreatedAt,
                        ServicesCount = s.Services.Count,
                        AppointmentsCount = s.Appointments.Count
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

        [HttpDelete("delete-customer/{id}")]
        public async Task<IActionResult> DeleteCustomer(int id)
        {
            try
            {
                var customer = await _context.Users.FirstOrDefaultAsync(u => u.Id == id && u.Role == "Customer");

                if (customer == null)
                {
                    return NotFound(new { Message = "Customer not found" });
                }

                // Delete customer's appointments first
                var appointments = await _context.Appointments.Where(a => a.CustomerId == id).ToListAsync();
                _context.Appointments.RemoveRange(appointments);

                _context.Users.Remove(customer);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"Customer deleted: {customer.Email}");
                return Ok(new { Message = "Customer deleted successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Delete customer error: {ex.Message}");
                return StatusCode(500, new { Message = "An error occurred while deleting customer" });
            }
        }

        [HttpDelete("delete-salon/{id}")]
        public async Task<IActionResult> DeleteSalon(int id)
        {
            try
            {
                var salon = await _context.Salons
                    .Include(s => s.User)
                    .Include(s => s.Services)
                    .Include(s => s.WorkingHours)
                    .Include(s => s.Appointments)
                    .FirstOrDefaultAsync(s => s.Id == id);

                if (salon == null)
                {
                    return NotFound(new { Message = "Salon not found" });
                }

                // Remove all related data
                _context.Appointments.RemoveRange(salon.Appointments);
                _context.SalonServices.RemoveRange(salon.Services);
                _context.WorkingHours.RemoveRange(salon.WorkingHours);
                _context.Salons.Remove(salon);
                _context.Users.Remove(salon.User);

                await _context.SaveChangesAsync();

                _logger.LogInformation($"Salon deleted: {salon.Name}");
                return Ok(new { Message = "Salon deleted successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Delete salon error: {ex.Message}");
                return StatusCode(500, new { Message = "An error occurred while deleting salon" });
            }
        }

        [HttpGet("dashboard-stats")]
        public async Task<IActionResult> GetDashboardStats()
        {
            try
            {
                var stats = new
                {
                    TotalCustomers = await _context.Users.CountAsync(u => u.Role == "Customer"),
                    PendingSalons = await _context.Users.CountAsync(u => u.Role == "Salon" && !u.IsApproved),
                    ApprovedSalons = await _context.Users.CountAsync(u => u.Role == "Salon" && u.IsApproved),
                    TotalAppointments = await _context.Appointments.CountAsync(),
                    TodaysAppointments = await _context.Appointments.CountAsync(a => a.AppointmentDate.Date == DateTime.Today)
                };

                return Ok(stats);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Dashboard stats error: {ex.Message}");
                return StatusCode(500, new { Message = "An error occurred while fetching dashboard stats" });
            }
        }
    }
}
