using System.Security.Claims;

namespace SalonBookingAPI.Helpers
{
    public static class ClaimHelper
    {
        public static int GetUserId(ClaimsPrincipal user)
        {
            var userIdClaim = user.FindFirst("userId");
            return userIdClaim != null ? int.Parse(userIdClaim.Value) : 0;
        }
        
        public static string GetUserRole(ClaimsPrincipal user)
        {
            return user.FindFirst(ClaimTypes.Role)?.Value ?? "";
        }
        
        public static int? GetSalonId(ClaimsPrincipal user)
        {
            var salonIdClaim = user.FindFirst("salonId");
            return salonIdClaim != null ? int.Parse(salonIdClaim.Value) : null;
        }
        
        public static bool IsApproved(ClaimsPrincipal user)
        {
            var approvedClaim = user.FindFirst("isApproved");
            return approvedClaim != null && bool.Parse(approvedClaim.Value);
        }
        
        public static string GetUserEmail(ClaimsPrincipal user)
        {
            return user.FindFirst("email")?.Value ?? "";
        }
        
        public static string GetUserName(ClaimsPrincipal user)
        {
            return user.FindFirst("name")?.Value ?? "";
        }
    }
}
