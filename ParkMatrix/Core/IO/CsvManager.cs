using System;
using System.Globalization;
using System.IO;
using ParkMatrix.Core.Models;
using ParkMatrix.Core.Structures;

namespace ParkMatrix.Core.IO
{
    public static class CsvManager
    {
        private static string DataFolder => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data");
        private static string MembersPath => Path.Combine(DataFolder, "members.csv");
        private static string ActiveVehiclesPath => Path.Combine(DataFolder, "active_vehicles.csv");
        private static string HistoryPath => Path.Combine(DataFolder, "history.csv");

        private static void EnsureDataDirectory()
        {
            if (!Directory.Exists(DataFolder))
                Directory.CreateDirectory(DataFolder);
        }

        // --- 1. ÜYELER (members.csv) ---
        public static void LoadMembers(MemberDirectory directory)
        {
            EnsureDataDirectory();
            if (!File.Exists(MembersPath))
            {
                // İlk kurulumda test için 3 hazır üye oluştur
                directory.RegisterMember(new Member("ahmet", "1234", "Ahmet Yılmaz", "34 IST 2026", "VIP"));
                directory.RegisterMember(new Member("zeynep", "1234", "Zeynep Kaya", "06 ANK 1923", "Standart"));
                directory.RegisterMember(new Member("mehmet", "1234", "Mehmet Demir", "35 IZM 555", "VIP"));
                SaveMembers(directory);
                return;
            }

            string[] lines = File.ReadAllLines(MembersPath);
            for (int i = 1; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i])) continue;
                string[] parts = lines[i].Split(',');
                if (parts.Length >= 5)
                {
                    directory.RegisterMember(new Member(parts[0], parts[1], parts[2], parts[3], parts[4]));
                }
            }
        }

        public static void SaveMembers(MemberDirectory directory)
        {
            EnsureDataDirectory();
            Member[] members = directory.GetAllMembers();
            string[] lines = new string[members.Length + 1];
            lines[0] = "Username,Password,FullName,PlateNumber,Tier";

            for (int i = 0; i < members.Length; i++)
            {
                Member m = members[i];
                lines[i + 1] = $"{m.Username},{m.Password},{m.FullName},{m.PlateNumber},{m.Tier}";
            }

            File.WriteAllLines(MembersPath, lines);
        }

        // --- 2. AKTİF ARAÇLAR (active_vehicles.csv) ---
        public static Vehicle[] LoadActiveVehicles()
        {
            EnsureDataDirectory();
            if (!File.Exists(ActiveVehiclesPath))
                return new Vehicle[0];

            string[] lines = File.ReadAllLines(ActiveVehiclesPath);
            int validCount = 0;
            for (int i = 1; i < lines.Length; i++)
                if (!string.IsNullOrWhiteSpace(lines[i])) validCount++;

            Vehicle[] vehicles = new Vehicle[validCount];
            int idx = 0;

            for (int i = 1; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i])) continue;
                string[] parts = lines[i].Split(',');
                if (parts.Length >= 6)
                {
                    int floor = int.Parse(parts[1]);
                    int dist = int.Parse(parts[3]);
                    DateTime entryTime = DateTime.ParseExact(parts[4], "o", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);

                    Vehicle v = new Vehicle(parts[0], floor, parts[2], dist, parts[5])
                    {
                        EntryTime = entryTime
                    };
                    vehicles[idx++] = v;
                }
            }

            return vehicles;
        }

        public static void SaveActiveVehicles(Vehicle[] vehicles)
        {
            EnsureDataDirectory();
            string[] lines = new string[vehicles.Length + 1];
            lines[0] = "PlateNumber,Floor,SpotCode,Distance,EntryTime,MemberTier";

            for (int i = 0; i < vehicles.Length; i++)
            {
                Vehicle v = vehicles[i];
                lines[i + 1] = $"{v.PlateNumber},{v.Floor},{v.SpotCode},{v.DistanceFromEntrance},{v.EntryTime.ToString("o", CultureInfo.InvariantCulture)},{v.MemberTier}";
            }

            File.WriteAllLines(ActiveVehiclesPath, lines);
        }

        // --- 3. GEÇMİŞ FİŞLER (history.csv) ---
        public static ParkingRecord[] LoadHistory()
        {
            EnsureDataDirectory();
            if (!File.Exists(HistoryPath))
            {
                // QuickSort, MergeSort ve Binary Search testi için başlangıç geçmiş kayıtları
                ParkingRecord[] seed = new ParkingRecord[]
                {
                    new ParkingRecord(1001, "34 KLM 412", "K1-P02", "Misafir", 2.5, 125.0, 0.0, 125.0, DateTime.Now.AddHours(-5)),
                    new ParkingRecord(1002, "06 ANK 1923", "K1-P05", "Standart", 4.0, 200.0, 50.0, 150.0, DateTime.Now.AddHours(-4)),
                    new ParkingRecord(1003, "34 IST 2026", "K2-P01", "VIP", 6.0, 300.0, 120.0, 180.0, DateTime.Now.AddHours(-3)),
                    new ParkingRecord(1004, "16 BRS 880", "K1-P08", "Misafir", 1.5, 75.0, 0.0, 75.0, DateTime.Now.AddHours(-2)),
                    new ParkingRecord(1005, "35 IZM 555", "K3-P03", "VIP", 5.0, 250.0, 100.0, 150.0, DateTime.Now.AddHours(-1))
                };
                SaveHistory(seed, seed.Length);
                return seed;
            }

            string[] lines = File.ReadAllLines(HistoryPath);
            int validCount = 0;
            for (int i = 1; i < lines.Length; i++)
                if (!string.IsNullOrWhiteSpace(lines[i])) validCount++;

            ParkingRecord[] records = new ParkingRecord[validCount];
            int idx = 0;

            for (int i = 1; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i])) continue;
                string[] parts = lines[i].Split(',');
                if (parts.Length >= 9)
                {
                    records[idx++] = new ParkingRecord(
                        int.Parse(parts[0]),
                        parts[1],
                        parts[2],
                        parts[3],
                        double.Parse(parts[4], CultureInfo.InvariantCulture),
                        double.Parse(parts[5], CultureInfo.InvariantCulture),
                        double.Parse(parts[6], CultureInfo.InvariantCulture),
                        double.Parse(parts[7], CultureInfo.InvariantCulture),
                        DateTime.ParseExact(parts[8], "o", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)
                    );
                }
            }

            return records;
        }

        public static void SaveHistory(ParkingRecord[] records, int count)
        {
            EnsureDataDirectory();
            string[] lines = new string[count + 1];
            lines[0] = "ReceiptId,PlateNumber,SpotCode,MemberTier,DurationHours,BaseFee,DiscountAmount,FinalFee,ExitTime";

            for (int i = 0; i < count; i++)
            {
                ParkingRecord r = records[i];
                lines[i + 1] = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0},{1},{2},{3},{4:F2},{5:F2},{6:F2},{7:F2},{8}",
                    r.ReceiptId, r.PlateNumber, r.SpotCode, r.MemberTier,
                    r.DurationHours, r.BaseFee, r.DiscountAmount, r.FinalFee,
                    r.ExitTime.ToString("o", CultureInfo.InvariantCulture)
                );
            }

            File.WriteAllLines(HistoryPath, lines);
        }
    }
}