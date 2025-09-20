namespace SalonBookingAPI.Services
{
    public interface IEmailService
    {
        Task SendAppointmentConfirmationAsync(string toEmail, string customerName, DateTime appointmentDate, 
            string timeSlot, string serviceName, decimal price, string salonName, string salonAddress);
        Task SendSalonApprovalAsync(string toEmail, string salonName, bool isApproved, string reason = "");
    }
}

