using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using ParkMatrix.Core.Models;

namespace ParkMatrix.Core.Services
{
    public class CityParkingManager
    {
        public List<ParkingLot> Lots { get; private set; } = new List<ParkingLot>();
        public ParkingLot ActiveLot { get; private set; }

        public CityParkingManager()
        {
            InitializeCityLots();
        }

        private void InitializeCityLots()
        {
            Lots = new List<ParkingLot>
            {
                new ParkingLot
                {
                    Id = "LOT-01",
                    Name = "Merkez Katlı Otopark",
                    District = "Merkez Meydan",
                    MapCoordinate = new Point(140, 90),
                    TotalCapacity = 30,
                    OccupiedCount = 19,
                    HourlyRate = 80m
                },
                new ParkingLot
                {
                    Id = "LOT-02",
                    Name = "Sahil Açık Otopark",
                    District = "Sahil Bulvarı",
                    MapCoordinate = new Point(520, 110),
                    TotalCapacity = 24,
                    OccupiedCount = 8,
                    HourlyRate = 65m
                },
                new ParkingLot
                {
                    Id = "LOT-03",
                    Name = "İstasyon Aktarma Otoparkı",
                    District = "Gar Caddesi",
                    MapCoordinate = new Point(170, 310),
                    TotalCapacity = 20,
                    OccupiedCount = 18,
                    HourlyRate = 70m
                },
                new ParkingLot
                {
                    Id = "LOT-04",
                    Name = "Teknopark & AVM Otoparkı",
                    District = "Kuzey Kampüs",
                    MapCoordinate = new Point(540, 300),
                    TotalCapacity = 36,
                    OccupiedCount = 14,
                    HourlyRate = 90m
                }
            };

            ActiveLot = Lots[0];
        }

        public void SelectLot(string lotId)
        {
            var found = Lots.FirstOrDefault(l => l.Id == lotId);
            if (found != null) ActiveLot = found;
        }

        /// <summary>
        /// Doluluk oranı ve saatlik ücreti ağırlıklandırarak en uygun otoparkı seçer.
        /// </summary>
        public ParkingLot RecommendBestLot()
        {
            return Lots
                .Where(l => l.EmptyCount > 0)
                .OrderBy(l => (l.OccupancyPercentage * 0.6) + ((double)l.HourlyRate * 0.4))
                .FirstOrDefault();
        }

        /// <summary>
        /// Arka planda rastgele bir otoparka sanal araç girişi veya çıkışı simüle eder.
        /// </summary>
        public string SimulateTrafficTick()
        {
            if (Lots.Count == 0) return string.Empty;

            var lot = Lots[Random.Shared.Next(Lots.Count)];
            bool isEntry = Random.Shared.Next(100) < 55; // %55 giriş, %45 çıkış ihtimali
            string randomPlate = $"{Random.Shared.Next(1, 82):00} {(char)Random.Shared.Next('A', 'Z')}{(char)Random.Shared.Next('A', 'Z')} {Random.Shared.Next(100, 999)}";

            if (isEntry && lot.EmptyCount > 0)
            {
                lot.OccupiedCount++;
                return $"[GİRİŞ] {randomPlate} → {lot.Name} ({lot.EmptyCount}/{lot.TotalCapacity} Boş)";
            }
            else if (!isEntry && lot.OccupiedCount > 0)
            {
                lot.OccupiedCount--;
                return $"[ÇIKIŞ] {randomPlate} ← {lot.Name} ({lot.EmptyCount}/{lot.TotalCapacity} Boş)";
            }

            return string.Empty;
        }
    }
}