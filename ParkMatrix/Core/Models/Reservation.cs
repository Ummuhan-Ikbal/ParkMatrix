using System.Security.Cryptography;

namespace ParkMatrix.Core.Models
{
    public class Reservation
    {
        public const double DepositFee = 10.0;

        public string Code { get; set; }
        public string PlateNumber { get; set; }
        public string MemberTier { get; set; }
        public int Floor { get; set; }
        public string SpotCode { get; set; }
        public DateTime StartTime { get; set; }
        public int DurationHours { get; set; }
        public DateTime EndTime => StartTime.AddHours(DurationHours);
        public DateTime GraceDeadline => StartTime.AddMinutes(15);
        public string Status { get; set; } // "Aktif", "GirişYapıldı", "İptal"

        public Reservation(string code, string plateNumber, string memberTier, int floor,
                           string spotCode, DateTime startTime, int durationHours, string status = "Aktif")
        {
            Code = code.Trim().ToUpperInvariant();
            PlateNumber = plateNumber.Trim().ToUpperInvariant();
            MemberTier = memberTier.Trim();
            Floor = floor;
            SpotCode = spotCode.Trim().ToUpperInvariant();
            StartTime = startTime;
            DurationHours = Math.Clamp(durationHours, 1, 4);
            Status = status.Trim();
        }

        public static string GenerateCode() => "RZ" + RandomNumberGenerator.GetInt32(100000, 1000000);
    }
}