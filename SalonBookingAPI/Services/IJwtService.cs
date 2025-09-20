using SalonBookingAPI.Models;

namespace SalonBookingAPI.Services
{
    public interface IJwtService
    {
        string GenerateToken(User user, int? salonId = null);
        bool ValidateToken(string token);
    }
}
