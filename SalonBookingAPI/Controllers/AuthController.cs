using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SalonBookingAPI.Data;
using SalonBookingAPI.DTOs;
using SalonBookingAPI.Models;
using SalonBookingAPI.Services;

namespace SalonBookingAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IJwtService _jwtService;
        private readonly ILogger<AuthController> _logger;

        public AuthController(AppDbContext context, IJwtService jwtService, ILogger<AuthController> logger)
        {
            _context = context;
            _jwtService = jwtService;
            _logger = logger;
        }

        [HttpPost("login")]
        public async Task<ActionResult<JwtResponse>> Login([FromBody] LoginRequest request)
        {
            try
            {
                var user = await _context.Users
                    .Include(u => u.Salon)
                    .FirstOrDefaultAsync(u => u.Email == request.Email);

                if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.Password))
                {
                    return Unauthorized(new { Message = "Invalid email or password" });
                }

                // Check if salon user is approved
                if (user.Role == "Salon" && !user.IsApproved)
                {
                    return Unauthorized(new { Message = "Your salon is pending admin approval" });
                }

                var token = _jwtService.GenerateToken(user, user.Salon?.Id);

                return Ok(new JwtResponse
                {
                    Token = token,
                    Role = user.Role,
                    UserId = user.Id,
                    SalonId = user.Salon?.Id,
                    IsApproved = user.IsApproved,
                    Name = user.Name,
                    Message = "Login successful"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Login error: {ex.Message}");
                return StatusCode(500, new { Message = "An error occurred during login" });
            }
        }

        [HttpPost("register/customer")]
        public async Task<ActionResult<JwtResponse>> RegisterCustomer([FromBody] CustomerRegisterRequest request)
        {
            try
            {
                if (await _context.Users.AnyAsync(u => u.Email == request.Email))
                {
                    return BadRequest(new { Message = "Email already exists" });
                }

                var user = new User
                {
                    Name = request.Name,
                    Email = request.Email,
                    Password = BCrypt.Net.BCrypt.HashPassword(request.Password),
                    Role = "Customer",
                    IsApproved = true
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                var token = _jwtService.GenerateToken(user);

                _logger.LogInformation($"New customer registered: {user.Email}");

                return Ok(new JwtResponse
                {
                    Token = token,
                    Role = user.Role,
                    UserId = user.Id,
                    IsApproved = user.IsApproved,
                    Name = user.Name,
                    Message = "Registration successful"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Customer registration error: {ex.Message}");
                return StatusCode(500, new { Message = "An error occurred during registration" });
            }
        }

        [HttpPost("register/salon")]
        public async Task<ActionResult<JwtResponse>> RegisterSalon([FromBody] SalonRegisterRequest request)
        {
            try
            {
                if (await _context.Users.AnyAsync(u => u.Email == request.Email))
                {
                    return BadRequest(new { Message = "Email already exists" });
                }

                var user = new User
                {
                    Name = request.OwnerName,
                    Email = request.Email,
                    Password = BCrypt.Net.BCrypt.HashPassword(request.Password),
                    Role = "Salon",
                    IsApproved = false // Needs admin approval
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                var salon = new Salon
                {
                    Name = request.SalonName,
                    Address = request.SalonAddress,
                    Phone = request.Phone,
                    UserId = user.Id
                };

                _context.Salons.Add(salon);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"New salon registered: {salon.Name} by {user.Email}");

                return Ok(new JwtResponse
                {
                    Token = "",
                    Role = user.Role,
                    UserId = user.Id,
                    SalonId = salon.Id,
                    IsApproved = false,
                    Name = user.Name,
                    Message = "Salon registered successfully. Waiting for admin approval."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Salon registration error: {ex.Message}");
                return StatusCode(500, new { Message = "An error occurred during registration" });
            }
        }
    }
}
