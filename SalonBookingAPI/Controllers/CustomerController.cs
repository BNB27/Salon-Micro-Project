using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SalonBookingAPI.Data;
using SalonBookingAPI.DTOs;
using SalonBookingAPI.Helpers;
using SalonBookingAPI.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SalonBookingAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Customer")]
    public class CustomerController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ILogger<CustomerController> _logger;

        public CustomerController(AppDbContext context, ILogger<CustomerController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpGet("my-appointments")]
        public async Task<IActionResult> GetMyAppointments()
        {
            try
            {
                var userId = ClaimHelper.GetUserId(User);

                var appointments = await _context.Appointments
                    .Include(a => a.Salon)
                    .Include(a => a.Service)
                    .Where(a => a.CustomerId == userId)
                    .OrderByDescending(a => a.AppointmentDate)
                    .ThenBy(a => a.TimeSlot)
                    .Select(a => new AppointmentResponse
                    {
                        Id = a.Id,
                        CustomerName = a.CustomerName,
                        CustomerEmail = a.CustomerEmail,
                        CustomerPhone = a.CustomerPhone,
                        SalonName = a.Salon.Name,
                        SalonAddress = a.Salon.Address,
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
                _logger.LogError($"Get customer appointments error: {ex.Message}");
                return StatusCode(500, new { Message = "An error occurred while fetching your appointments" });
            }
        }

        [HttpGet("profile")]
        public async Task<IActionResult> GetProfile()
        {
            try
            {
                var userId = ClaimHelper.GetUserId(User);

                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.Id == userId);

                if (user == null)
                {
                    return NotFound(new { Message = "User not found" });
                }

                var appointmentCount = await _context.Appointments
                    .CountAsync(a => a.CustomerId == userId);

                return Ok(new
                {
                    user.Id,
                    user.Name,
                    user.Email,
                    user.CreatedAt,
                    AppointmentCount = appointmentCount
                });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Get profile error: {ex.Message}");
                return StatusCode(500, new { Message = "An error occurred while fetching profile" });
            }
        }

        [HttpGet("available-salons")]
        public async Task<IActionResult> GetAvailableSalons()
        {
            try
            {
                var salons = await _context.Salons
                    .Include(s => s.User)
                    .Include(s => s.Services)
                    .Where(s => s.User.IsApproved && s.Services.Any())
                    .Select(s => new
                    {
                        s.Id,
                        s.Name,
                        s.Address,
                        s.Phone,
                        ServicesCount = s.Services.Count(sv => sv.IsActive),
                        MinPrice = s.Services.Where(sv => sv.IsActive).Min(sv => sv.Price),
                        MaxPrice = s.Services.Where(sv => sv.IsActive).Max(sv => sv.Price)
                    })
                    .ToListAsync();

                return Ok(new { Count = salons.Count, Salons = salons });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Get available salons error: {ex.Message}");
                return StatusCode(500, new { Message = "An error occurred while fetching salons" });
            }
        }

        [HttpGet("salon/{salonId}/services")]
        public async Task<IActionResult> GetSalonServices(int salonId)
        {
            try
            {
                var salon = await _context.Salons
                    .Where(s => s.Id == salonId && s.User.IsApproved)
                    .Select(s => new
                    {
                        s.Id,
                        s.Name,
                        s.Address,
                        s.Phone
                    })
                    .FirstOrDefaultAsync();

                if (salon == null)
                {
                    return NotFound(new { Message = "Salon not found or not approved" });
                }

                var services = await _context.SalonServices
                    .Where(s => s.SalonId == salonId && s.IsActive)
                    .Select(s => new
                    {
                        s.Id,
                        s.Name,
                        s.Description,
                        s.Price
                    })
                    .ToListAsync();

                return Ok(new
                {
                    Salon = salon,
                    Services = services
                });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Get salon services error: {ex.Message}\nStackTrace: {ex.StackTrace}");
                return StatusCode(500, new { Message = "An error occurred while fetching salon services" });
            }
        }

        [HttpGet("salon/{salonId}/available-slots")]
        public async Task<IActionResult> GetAvailableSlots(int salonId, [FromQuery] DateTime date)
        {
            try
            {
                if (date.Date < DateTime.Today)
                {
                    return BadRequest(new { Message = "Cannot check availability for past dates" });
                }

                var dayOfWeek = (int)date.DayOfWeek;
                var workingHours = await _context.WorkingHours
                    .FirstOrDefaultAsync(w => w.SalonId == salonId && w.DayOfWeek == dayOfWeek);

                if (workingHours == null || workingHours.IsClosed)
                {
                    return Ok(new
                    {
                        Date = date.ToString("yyyy-MM-dd"),
                        AvailableSlots = new List<string>(),
                        Message = "Salon is closed on this day"
                    });
                }

                var timeSlots = GenerateTimeSlots(workingHours.OpenTime, workingHours.CloseTime);

                var bookedSlots = await _context.Appointments
                    .Where(a => a.SalonId == salonId &&
                                a.AppointmentDate.Date == date.Date &&
                                a.Status != "Cancelled")
                    .Select(a => a.TimeSlot)
                    .ToListAsync();

                var availableSlots = timeSlots.Except(bookedSlots).ToList();

                return Ok(new
                {
                    Date = date.ToString("yyyy-MM-dd"),
                    TotalSlots = timeSlots.Count,
                    BookedSlots = bookedSlots.Count,
                    AvailableSlots = availableSlots,
                    AvailableCount = availableSlots.Count
                });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Get available slots error: {ex.Message}");
                return StatusCode(500, new { Message = "An error occurred while checking availability" });
            }
        }

        private List<string> GenerateTimeSlots(TimeSpan openTime, TimeSpan closeTime)
        {
            var slots = new List<string>();
            var current = openTime;

            while (current < closeTime)
            {
                var time = DateTime.Today.Add(current);
                slots.Add(time.ToString("hh:mm tt"));
                current = current.Add(TimeSpan.FromMinutes(30));
            }

            return slots;
        }
    }
}
