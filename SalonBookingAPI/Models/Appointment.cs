using System.ComponentModel.DataAnnotations;

namespace SalonBookingAPI.Models
{
    public class Appointment
    {
        public int Id { get; set; }
        
        // Customer
        public int CustomerId { get; set; }
        public User Customer { get; set; } = null!;
        
        [MaxLength(100)]
        public string CustomerName { get; set; } = "";
        
        [MaxLength(150)]
        public string CustomerEmail { get; set; } = "";
        
        [MaxLength(15)]
        public string CustomerPhone { get; set; } = "";
        
        // Salon
        public int SalonId { get; set; }
        public Salon Salon { get; set; } = null!;
        
        // Service
        public int ServiceId { get; set; }
        public SalonService Service { get; set; } = null!;
        
        public string ServiceName { get; set; } = "";
        public decimal ServicePrice { get; set; }
        
        // Appointment details
        public DateTime AppointmentDate { get; set; }
        public string TimeSlot { get; set; } = "";
        
        public string Status { get; set; } = "Confirmed";
        
        [MaxLength(500)]
        public string Notes { get; set; } = "";
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
