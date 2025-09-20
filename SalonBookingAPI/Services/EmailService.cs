using System.Net;
using System.Net.Mail;

namespace SalonBookingAPI.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendAppointmentConfirmationAsync(string toEmail, string customerName, 
            DateTime appointmentDate, string timeSlot, string serviceName, decimal price, 
            string salonName, string salonAddress)
        {
            try
            {
                var smtpSettings = GetSmtpSettings();
                
                using var smtpClient = new SmtpClient(smtpSettings.Server, smtpSettings.Port)
                {
                    Credentials = new NetworkCredential(smtpSettings.Email, smtpSettings.Password),
                    EnableSsl = true
                };

                var subject = "✅ Appointment Confirmed - " + salonName;
                var body = CreateAppointmentEmailBody(customerName, appointmentDate, timeSlot, 
                    serviceName, price, salonName, salonAddress);

                var mailMessage = new MailMessage
                {
                    From = new MailAddress(smtpSettings.Email, smtpSettings.SenderName),
                    Subject = subject,
                    Body = body,
                    IsBodyHtml = false
                };

                mailMessage.To.Add(toEmail);
                
                await smtpClient.SendMailAsync(mailMessage);
                _logger.LogInformation($"✅ Appointment confirmation sent to {toEmail}");
            }
            catch (Exception ex)
            {
                _logger.LogError($"❌ Failed to send email to {toEmail}: {ex.Message}");
            }
        }

        public async Task SendSalonApprovalAsync(string toEmail, string salonName, bool isApproved, string reason = "")
        {
            try
            {
                var smtpSettings = GetSmtpSettings();
                
                using var smtpClient = new SmtpClient(smtpSettings.Server, smtpSettings.Port)
                {
                    Credentials = new NetworkCredential(smtpSettings.Email, smtpSettings.Password),
                    EnableSsl = true
                };

                var subject = isApproved ? "🎉 Salon Approved!" : "❌ Salon Registration Rejected";
                var body = CreateSalonApprovalEmailBody(salonName, isApproved, reason);

                var mailMessage = new MailMessage
                {
                    From = new MailAddress(smtpSettings.Email, smtpSettings.SenderName),
                    Subject = subject,
                    Body = body,
                    IsBodyHtml = false
                };

                mailMessage.To.Add(toEmail);
                
                await smtpClient.SendMailAsync(mailMessage);
                _logger.LogInformation($"✅ Salon approval email sent to {toEmail}");
            }
            catch (Exception ex)
            {
                _logger.LogError($"❌ Failed to send approval email to {toEmail}: {ex.Message}");
            }
        }

        private SmtpSettings GetSmtpSettings()
        {
            return new SmtpSettings
            {
                Server = _configuration["EmailSettings:SmtpServer"]!,
                Port = int.Parse(_configuration["EmailSettings:Port"]!),
                Email = _configuration["EmailSettings:SenderEmail"]!,
                Password = _configuration["EmailSettings:SenderPassword"]!,
                SenderName = _configuration["EmailSettings:SenderName"]!
            };
        }

        private string CreateAppointmentEmailBody(string customerName, DateTime appointmentDate, 
            string timeSlot, string serviceName, decimal price, string salonName, string salonAddress)
        {
            return $@"
Dear {customerName},

🎉 Your appointment has been confirmed!

📋 APPOINTMENT DETAILS:
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
📅 Date: {appointmentDate:dddd, MMMM dd, yyyy}
🕐 Time: {timeSlot}
💇‍♀️ Service: {serviceName}
💰 Price: ₹{price:F2}

🏪 SALON DETAILS:
💼 Name: {salonName}
📍 Address: {salonAddress}
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

📝 IMPORTANT REMINDERS:
• Please arrive 10 minutes before your scheduled time
• Bring a valid ID for verification
• Payment can be made via Cash, UPI, or Card at the salon
• If you need to reschedule, please contact us at least 24 hours in advance

Thank you for choosing {salonName}. We look forward to serving you!

Best regards,
Salon Booking Team

---
This is an automated message. Please do not reply to this email.
            ";
        }

        private string CreateSalonApprovalEmailBody(string salonName, bool isApproved, string reason)
        {
            if (isApproved)
            {
                return $@"
Dear {salonName} Owner,

🎉 Congratulations! Your salon has been APPROVED!

Your salon ""{salonName}"" is now active on our platform. You can:
• Add your services and pricing
• Set your working hours
• Start receiving customer bookings

Next steps:
1. Log in to your account
2. Add your services (₹100-₹300 range)
3. Set your working hours
4. Start accepting appointments!

Welcome to our salon network!

Best regards,
Admin Team
                ";
            }
            else
            {
                return $@"
Dear {salonName} Owner,

We regret to inform you that your salon registration has been rejected.

Salon: {salonName}
Reason: {reason}

You can reapply after addressing the mentioned concerns.

Best regards,
Admin Team
                ";
            }
        }

        private class SmtpSettings
        {
            public string Server { get; set; } = "";
            public int Port { get; set; }
            public string Email { get; set; } = "";
            public string Password { get; set; } = "";
            public string SenderName { get; set; } = "";
        }
    }
}
