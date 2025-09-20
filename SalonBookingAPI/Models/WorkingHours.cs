namespace SalonBookingAPI.Models
{
    public class WorkingHours
    {
        public int Id { get; set; }
        
        public int SalonId { get; set; }
        public Salon Salon { get; set; } = null!;
        
        public int DayOfWeek { get; set; } // 0=Sunday, 1=Monday, etc.
        public TimeSpan OpenTime { get; set; }
        public TimeSpan CloseTime { get; set; }
        public bool IsClosed { get; set; } = false;
    }
}
