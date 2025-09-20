using System.ComponentModel.DataAnnotations;

namespace SalonBookingAPI.DTOs
{
    public class LoginRequest
    {
        [Required, EmailAddress]
        public string Email { get; set; } = "";
        
        [Required]
        public string Password { get; set; } = "";
    }
    
    public class CustomerRegisterRequest
    {
        [Required, MaxLength(100)]
        public string Name { get; set; } = "";
        
        [Required, EmailAddress]
        public string Email { get; set; } = "";
        
        [Required, MinLength(6)]
        public string Password { get; set; } = "";
    }
    
    public class SalonRegisterRequest
    {
        [Required, MaxLength(100)]
        public string OwnerName { get; set; } = "";
        
        [Required, EmailAddress]
        public string Email { get; set; } = "";
        
        [Required, MinLength(6)]
        public string Password { get; set; } = "";
        
        [Required, MaxLength(100)]
        public string SalonName { get; set; } = "";
        
        [Required, MaxLength(200)]
        public string SalonAddress { get; set; } = "";
        
        [MaxLength(15)]
        public string Phone { get; set; } = "";
    }
    
    public class JwtResponse
    {
        public string Token { get; set; } = "";
        public string Role { get; set; } = "";
        public int UserId { get; set; }
        public int? SalonId { get; set; }
        public bool IsApproved { get; set; }
        public string Name { get; set; } = "";
        public string Message { get; set; } = "";
    }
}
