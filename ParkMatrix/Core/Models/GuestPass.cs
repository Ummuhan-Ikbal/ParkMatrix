using System.Security.Cryptography;

namespace ParkMatrix.Core.Models
{
    // Kampüs dışından gelen ziyaretçiler için GÜNLÜK, ÜCRETSİZ geçici park kartı.
    // Kart düzenlendiği günün 23:59:59'una kadar geçerlidir ve sadece Öğrenci katına (3. Kat) park hakkı verir.
    public class GuestPass
    {
        public const string TierName = "Ziyaretçi";

        public string Code { get; }
        public string FullName { get; }
        public string PlateNumber { get; }
        public string Purpose { get; }
        public DateTime IssuedAt { get; }
        public DateTime ValidUntil { get; }

        public bool IsValidNow => DateTime.Now <= ValidUntil;

        public GuestPass(string code, string fullName, string plate, string purpose, DateTime issuedAt, DateTime validUntil)
        {
            Code = code.Trim().ToUpperInvariant();
            FullName = fullName.Trim();
            PlateNumber = plate.Trim().ToUpperInvariant();
            Purpose = purpose.Trim();
            IssuedAt = issuedAt;
            ValidUntil = validUntil;
        }

        // Yeni kart: "MG" + 6 rakam (okul kodu simülasyonu), bugün 23:59:59'a kadar geçerli
        public static GuestPass Issue(string fullName, string plate, string purpose)
        {
            DateTime now = DateTime.Now;
            DateTime endOfDay = now.Date.AddDays(1).AddSeconds(-1);
            string code = "MG" + RandomNumberGenerator.GetInt32(100000, 1000000);
            return new GuestPass(code, fullName, plate, purpose, now, endOfDay);
        }

        // Oturum için geçici üye nesnesi (üye dizinine EKLENMEZ, members.csv'ye yazılmaz)
        public Member ToSessionMember()
        {
            return new Member(Code, string.Empty, FullName, PlateNumber, TierName, Code);
        }
    }
}