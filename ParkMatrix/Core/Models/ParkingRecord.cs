using System;

namespace ParkMatrix.Core.Models
{
    public class ParkingRecord
    {
        public int ReceiptId { get; set; }
        public string PlateNumber { get; set; }
        public string SpotCode { get; set; }
        public string MemberTier { get; set; }
        public double DurationHours { get; set; }
        public double BaseFee { get; set; }
        public double DiscountAmount { get; set; }
        public double FinalFee { get; set; }
        public DateTime ExitTime { get; set; }

        public ParkingRecord(int receiptId, string plateNumber, string spotCode, string memberTier,
                             double durationHours, double baseFee, double discountAmount, double finalFee, DateTime exitTime)
        {
            ReceiptId = receiptId;
            PlateNumber = plateNumber;
            SpotCode = spotCode;
            MemberTier = memberTier;
            DurationHours = durationHours;
            BaseFee = baseFee;
            DiscountAmount = discountAmount;
            FinalFee = finalFee;
            ExitTime = exitTime;
        }
    }
}