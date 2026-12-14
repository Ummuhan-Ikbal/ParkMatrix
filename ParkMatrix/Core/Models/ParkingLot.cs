using System;
using System.Collections.Generic;
using System.Drawing;
using ParkMatrix.Core.Structures;

namespace ParkMatrix.Core.Models
{
    public class ParkingLot
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string District { get; set; }
        public Point MapCoordinate { get; set; } // Şehir haritasındaki (X, Y) konumu
        public int TotalCapacity { get; set; }
        public decimal HourlyRate { get; set; }

        // Her otoparkın kendi veri yapıları (Mevcut sınıflarını doğrudan kullanır)
        public AvlTree VehicleTree { get; set; } = new AvlTree();
        public List<ParkingSpot> Spots { get; set; } = new List<ParkingSpot>();

        public int OccupiedCount { get; set; }
        public int EmptyCount => Math.Max(0, TotalCapacity - OccupiedCount);
        public double OccupancyPercentage => TotalCapacity == 0 ? 0 : (OccupiedCount * 100.0) / TotalCapacity;

        public Color StatusColor
        {
            get
            {
                if (OccupancyPercentage >= 90) return Color.FromArgb(220, 53, 69);   // Kırmızı (Dolu/Kritik)
                if (OccupancyPercentage >= 60) return Color.FromArgb(245, 158, 11);  // Turuncu (Yoğun)
                return Color.FromArgb(34, 197, 94);                                  // Yeşil (Müsait)
            }
        }

        public string StatusText => EmptyCount == 0 ? "DOLU" : $"{EmptyCount} / {TotalCapacity} Boş";
    }
}