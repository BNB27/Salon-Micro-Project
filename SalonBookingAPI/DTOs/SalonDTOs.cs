using System.ComponentModel.DataAnnotations;

namespace SalonBookingAPI.DTOs
{
    public class CreateServiceRequest
    {
        [Required, MaxLength(100)]
        public string Name { get; set; } = "";
        
        [MaxLength(300)]
        public string Description { get; set; } = "";
        
        [Required, Range(100, 300)]
        public decimal Price { get; set; }
        
        [Required, Range(15, 180)]
        public int Duration { get; set; }
        
        [Required, MaxLength(50)]
        public string Category { get; set; } = "";
    }
    
    public class CreateWorkingHoursRequest
    {
        [Required, Range(0, 6)]
        public int DayOfWeek { get; set; }
        
        [Required]
        public TimeSpan OpenTime { get; set; }
        
        [Required]
        public TimeSpan CloseTime { get; set; }
        
        public bool IsClosed { get; set; } = false;
    }
    
    public class SalonApprovalRequest
    {
        public int SalonId { get; set; }
        public bool IsApproved { get; set; }
        public string Reason { get; set; } = "";
    }
}
