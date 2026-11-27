using ParkMatrix.Core.Models;

namespace ParkMatrix.Core.Algorithms
{
    public static class SearchAlgorithms
    {
        // Sıralı ParkingRecord dizisinde Fiş ID'sine göre O(log n) Binary Search
        public static ParkingRecord BinarySearchByReceiptId(ParkingRecord[] sortedByIdAsc, int targetReceiptId, out int steps)
        {
            steps = 0;
            if (sortedByIdAsc == null || sortedByIdAsc.Length == 0)
                return null;

            int left = 0;
            int right = sortedByIdAsc.Length - 1;

            while (left <= right)
            {
                steps++;
                int mid = left + (right - left) / 2;

                if (sortedByIdAsc[mid].ReceiptId == targetReceiptId)
                    return sortedByIdAsc[mid];

                if (sortedByIdAsc[mid].ReceiptId < targetReceiptId)
                    left = mid + 1;
                else
                    right = mid - 1;
            }

            return null;
        }
    }
}