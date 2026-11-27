using System;

namespace ParkMatrix.Core.Models
{
    public enum ActionType
    {
        Park,
        Exit
    }

    public class ParkAction
    {
        public ActionType Type { get; set; }
        public Vehicle VehicleData { get; set; }
        public DateTime ActionTime { get; set; }

        public ParkAction(ActionType type, Vehicle vehicle)
        {
            Type = type;
            VehicleData = new Vehicle(vehicle.PlateNumber, vehicle.Floor, vehicle.SpotCode, vehicle.DistanceFromEntrance, vehicle.MemberTier)
            {
                EntryTime = vehicle.EntryTime
            };
            ActionTime = DateTime.Now;
        }
    }
}