using ParkMatrix.UI;

namespace ParkMatrix.Core.Models
{
    public class Member
    {
        public string Username { get; set; }
        public string Password { get; set; }
        public string FullName { get; set; }
        public string PlateNumber { get; set; }
        public string Tier { get; set; } // "Akademisyen", "Engelli", "Memur", "Öğrenci"
        public string InstitutionalId { get; set; } // 8 haneli: MA/ME/MM/MO + 6 rakam

        public Member(string username, string password, string fullName, string plateNumber, string tier, string institutionalId = "")
        {
            Username = username.Trim().ToLowerInvariant();
            Password = password;
            FullName = fullName.Trim();
            PlateNumber = plateNumber.Trim().ToUpperInvariant();
            Tier = NormalizeTier(tier);
            InstitutionalId = (institutionalId ?? string.Empty).Trim().ToUpperInvariant();
        }

        private static string NormalizeTier(string tier)
        {
            string t = (tier ?? string.Empty).Trim();
            if (t.Equals("VIP", StringComparison.OrdinalIgnoreCase)) return "Akademisyen";
            if (t.Equals("Standart", StringComparison.OrdinalIgnoreCase)) return "Memur";
            return string.IsNullOrEmpty(t) ? "Öğrenci" : t;
        }

        public static string GetExpectedPrefix(string tier)
        {
            return NormalizeTier(tier) switch
            {
                "Akademisyen" => "MA",
                "Engelli" => "ME",
                "Memur" => "MM",
                "Öğrenci" => "MO",
                "Ziyaretçi" => "MG",
                _ => "MO"
            };
        }

        public static bool IsValidInstitutionalId(string tier, string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            string code = id.Trim().ToUpperInvariant();
            if (code.Length != 8) return false;

            string prefix = GetExpectedPrefix(tier);
            if (!code.StartsWith(prefix, StringComparison.Ordinal)) return false;

            for (int i = 2; i < 8; i++)
            {
                if (!char.IsDigit(code[i])) return false;
            }
            return true;
        }

        public double GetDiscountRate()
        {
            return Tier switch
            {
                "Engelli" => 1.00,      // %100 Ücretsiz
                "Akademisyen" => 0.40,  // %40 İndirim
                "Memur" => 0.25,        // %25 İndirim
                "Öğrenci" => 0.15,     // %15 İndirim
                "Ziyaretçi" => 1.00,
                _ => 0.0
            };
        }

        public int GetPrimaryFloor()
        {
            return Tier switch
            {
                "Akademisyen" => 1,
                "Engelli" => 1,
                "Memur" => 2,
                "Öğrenci" => 3,
                "Ziyaretçi" => 3,
                _ => 3
            };
        }

        public bool IsGuest => Tier == "Ziyaretçi";

        public bool HasOverflowPrivilege()
        {
            return Tier == "Akademisyen" || Tier == "Engelli";
        }
    }
}