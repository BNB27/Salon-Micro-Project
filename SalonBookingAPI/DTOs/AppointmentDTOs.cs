using System.ComponentModel.DataAnnotations;

namespace SalonBookingAPI.DTOs
{
    public class BookAppointmentRequest
    {
        [Required, MaxLength(100)]
        public string CustomerName { get; set; } = "";
        
        [Required, EmailAddress]
        public string CustomerEmail { get; set; } = "";
        
        [MaxLength(15)]
        public string CustomerPhone { get; set; } = "";
        
        [Required]
        public int SalonId { get; set; }
        
        [Required]
        public int ServiceId { get; set; }
        
        [Required]
        public DateTime AppointmentDate { get; set; }
        
        [Required]
        public string TimeSlot { get; set; } = "";
        
        [MaxLength(500)]
        public string Notes { get; set; } = "";
    }
    
    public class AppointmentResponse
    {
        public int Id { get; set; }
        public string CustomerName { get; set; } = "";
        public string CustomerEmail { get; set; } = "";
        public string CustomerPhone { get; set; } = "";
        public string SalonName { get; set; } = "";
        public string SalonAddress { get; set; } = "";
        public string ServiceName { get; set; } = "";
        public decimal ServicePrice { get; set; }
        public DateTime AppointmentDate { get; set; }
        public string TimeSlot { get; set; } = "";
        public string Status { get; set; } = "";
        public string Notes { get; set; } = "";
        public DateTime CreatedAt { get; set; }
    }
}
