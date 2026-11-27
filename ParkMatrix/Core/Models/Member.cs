using ParkMatrix.UI;

namespace ParkMatrix.Core.Models
{
    public class Member
    {
        public string Username { get; set; }
        public string Password { get; set; }
        public string FullName { get; set; }
        public string PlateNumber { get; set; }
        public string Tier { get; set; } // "Standart" (%25) veya "VIP" (%40)

        public Member(string username, string password, string fullName, string plateNumber, string tier)
        {
            Username = username.Trim().ToLowerInvariant();
            Password = password;
            FullName = fullName.Trim();
            PlateNumber = plateNumber.Trim().ToUpperInvariant();
            Tier = tier;
        }

        public double GetDiscountRate()
        {
            if (Tier == "VIP") return 0.40;
            if (Tier == "Standart") return 0.25;
            return 0.0;
        }
    }
}