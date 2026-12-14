namespace ParkMatrix.Core.Models
{
    public class ParkingSpot
    {
        public int Floor { get; set; }           // 1, 2 veya 3. Kat
        public string SpotCode { get; set; }     // Örn: K1-P01, K2-P05
        public int Row { get; set; }
        public int Col { get; set; }
        public bool IsOccupied { get; set; }
        public string PlateNumber { get; set; }

        // Engelli bireylere özel ayrılmış alan (sadece "Engelli" üyelik tipi kullanabilir)
        public bool IsDisabledOnly { get; set; }

        public ParkingSpot(int floor, string spotCode, int row, int col)
        {
            Floor = floor;
            SpotCode = spotCode;
            Row = row;
            Col = col;
            IsOccupied = false;
            PlateNumber = string.Empty;
        }
    }
}