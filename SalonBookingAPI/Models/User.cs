using System.ComponentModel.DataAnnotations;

namespace SalonBookingAPI.Models
{
    public class User
    {
        public int Id { get; set; }
        
        [Required, MaxLength(100)]
        public string Name { get; set; } = "";
        
        [Required, MaxLength(150)]
        public string Email { get; set; } = "";
        
        [Required]
        public string Password { get; set; } = "";
        
        [Required]
        public string Role { get; set; } = "Customer"; // Admin, Salon, Customer
        
        public bool IsApproved { get; set; } = true; // false for Salon until admin approves
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        // Navigation properties
        public Salon? Salon { get; set; }
        public List<Appointment> CustomerAppointments { get; set; } = new();
    }
}
