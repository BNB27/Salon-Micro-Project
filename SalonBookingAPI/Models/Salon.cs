using System.ComponentModel.DataAnnotations;

namespace SalonBookingAPI.Models
{
    public class Salon
    {
        public int Id { get; set; }
        
        [Required, MaxLength(100)]
        public string Name { get; set; } = "";
        
        [Required, MaxLength(200)]
        public string Address { get; set; } = "";
        
        [MaxLength(15)]
        public string Phone { get; set; } = "";
        
        // Foreign key to User (Salon owner)
        public int UserId { get; set; }
        public User User { get; set; } = null!;
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        // Navigation properties
        public List<SalonService> Services { get; set; } = new();
        public List<WorkingHours> WorkingHours { get; set; } = new();
        public List<Appointment> Appointments { get; set; } = new();
    }
}
