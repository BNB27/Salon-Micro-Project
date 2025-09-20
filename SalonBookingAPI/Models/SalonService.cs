using System.ComponentModel.DataAnnotations;

namespace SalonBookingAPI.Models
{
    public class SalonService
    {
        public int Id { get; set; }
        
        public int SalonId { get; set; }
        public Salon Salon { get; set; } = null!;
        
        [Required, MaxLength(100)]
        public string Name { get; set; } = "";
        
        [MaxLength(300)]
        public string Description { get; set; } = "";
        
        public decimal Price { get; set; }
        public int Duration { get; set; } // minutes
        
        [MaxLength(50)]
        public string Category { get; set; } = "";
        
        public bool IsActive { get; set; } = true;
        
        // Navigation properties
        public List<Appointment> Appointments { get; set; } = new();
    }
}
