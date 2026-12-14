using System.Globalization;
using ParkMatrix.Core.Models;
using ParkMatrix.Core.Structures;

namespace ParkMatrix.Core.Services
{
    public class ReservationManager
    {
        private readonly Dictionary<string, Reservation> byCode = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, List<Reservation>> bySpot = new(StringComparer.OrdinalIgnoreCase);
        private readonly ReservationMinHeap expiryHeap = new();

        private static string FilePath => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", "reservations.csv");

        public IEnumerable<Reservation> All => byCode.Values.OrderBy(r => r.StartTime);

        public void Load()
        {
            byCode.Clear();
            bySpot.Clear();
            if (!File.Exists(FilePath)) return;

            foreach (string line in File.ReadAllLines(FilePath).Skip(1))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] p = line.Split(',');
                if (p.Length < 8) continue;
                var r = new Reservation(
                    p[0], p[1], p[2], int.Parse(p[3]), p[4],
                    DateTime.Parse(p[5], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                    int.Parse(p[6]), p[7]);
                Index(r);
            }
        }

        public void Save()
        {
            string dir = Path.GetDirectoryName(FilePath)!;
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            var lines = new List<string> { "Code,Plate,Tier,Floor,SpotCode,StartTime,DurationHours,Status" };
            foreach (Reservation r in byCode.Values)
            {
                lines.Add(string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3},{4},{5},{6},{7}",
                    r.Code, r.PlateNumber, r.MemberTier, r.Floor, r.SpotCode,
                    r.StartTime.ToString("o", CultureInfo.InvariantCulture), r.DurationHours, r.Status));
            }
            File.WriteAllLines(FilePath, lines);
        }

        private void Index(Reservation r)
        {
            byCode[r.Code] = r;
            if (!bySpot.TryGetValue(r.SpotCode, out var list))
                bySpot[r.SpotCode] = list = new List<Reservation>();
            list.Add(r);
            list.Sort((a, b) => a.StartTime.CompareTo(b.StartTime));
            if (r.Status == "Aktif") expiryHeap.Push(r);
        }

        public bool HasConflict(string spotCode, DateTime start, DateTime end)
        {
            if (!bySpot.TryGetValue(spotCode, out var list)) return false;
            foreach (Reservation r in list)
            {
                if (r.Status != "Aktif") continue;
                if (start < r.EndTime.AddMinutes(15) && end > r.StartTime.AddMinutes(-30))
                    return true;
            }
            return false;
        }

        public Reservation? Create(Member member, ParkingSpot spot, DateTime simNow, DateTime startTime, int hours, out string error)
        {
            error = string.Empty;
            if (member.IsGuest) { error = "Misafir kullanıcı rezervasyon yapamaz."; return null; }
            if (spot.Floor == 1 && member.Tier != "Engelli" && spot.SpotCode.Contains("ENG"))
            { error = "Engelli alanları sadece Engelli üyelere ayrılır."; return null; }
            if (startTime <= simNow || startTime > simNow.AddHours(24))
            { error = "Başlangıç en fazla 24 saat sonrası olmalıdır."; return null; }
            if (hours < 1 || hours > 4) { error = "Süre en fazla 4 saat olmalıdır."; return null; }
            if (HasConflict(spot.SpotCode, startTime, startTime.AddHours(hours)))
            { error = "Seçilen saat aralığında çakışma var."; return null; }

            var r = new Reservation(Reservation.GenerateCode(), member.PlateNumber, member.Tier, spot.Floor, spot.SpotCode, startTime, hours);
            Index(r);
            Save();
            return r;
        }

        public Reservation? GetLockedActiveReservation(string spotCode, DateTime simNow) =>
            bySpot.TryGetValue(spotCode, out var list)
                ? list.FirstOrDefault(r => r.Status == "Aktif" && simNow >= r.StartTime.AddMinutes(-30))
                : null;

        public bool CanUseSpot(ParkingSpot spot, string plate, string tier, DateTime simNow, out Reservation? matchingReservation)
        {
            matchingReservation = null;
            if (spot.Floor == 1 && spot.SpotCode.Contains("ENG") && tier != "Engelli") return false;
            Reservation? locked = GetLockedActiveReservation(spot.SpotCode, simNow);
            if (locked == null) return true;
            if (string.Equals(locked.PlateNumber, plate, StringComparison.OrdinalIgnoreCase))
            {
                matchingReservation = locked;
                return true;
            }
            return false;
        }

        public int ExpireDue(DateTime simNow)
        {
            int cancelled = 0;
            while (expiryHeap.Peek() is { } top && top.GraceDeadline <= simNow)
            {
                expiryHeap.Pop();
                if (top.Status == "Aktif") { top.Status = "İptal"; cancelled++; }
            }
            if (cancelled > 0) Save();
            return cancelled;
        }

        public double ConsumeDepositOnExit(string plate, DateTime simNow)
        {
            Reservation? r = byCode.Values.FirstOrDefault(x =>
                x.Status == "Aktif" &&
                string.Equals(x.PlateNumber, plate, StringComparison.OrdinalIgnoreCase) &&
                simNow <= x.GraceDeadline);
            if (r == null) return 0.0;
            r.Status = "GirişYapıldı";
            Save();
            return Reservation.DepositFee;
        }
    }
}