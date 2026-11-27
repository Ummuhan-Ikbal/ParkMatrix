using System;

namespace ParkMatrix.Core.Models
{
    public class Vehicle
    {
        public string PlateNumber { get; set; }
        public int Floor { get; set; }
        public string SpotCode { get; set; }
        public DateTime EntryTime { get; set; }
        public int DistanceFromEntrance { get; set; }
        public string MemberTier { get; set; } // "Misafir", "Standart", "VIP"

        public Vehicle(string plateNumber, int floor, string spotCode, int distanceFromEntrance, string memberTier = "Misafir")
        {
            PlateNumber = plateNumber;
            Floor = floor;
            SpotCode = spotCode;
            EntryTime = DateTime.Now;
            DistanceFromEntrance = distanceFromEntrance;
            MemberTier = memberTier;
        }
    }
}