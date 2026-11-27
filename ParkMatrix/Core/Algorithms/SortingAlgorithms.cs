using System.Diagnostics;
using ParkMatrix.Core.Models;

namespace ParkMatrix.Core.Algorithms
{
    public enum SortCriterion
    {
        FinalFeeDesc,
        DurationDesc,
        ReceiptIdAsc
    }

    public struct SortMetrics
    {
        public string AlgorithmName;
        public long Comparisons;
        public double ElapsedMs;
    }

    public static class SortingAlgorithms
    {
        private static int CompareRecords(ParkingRecord a, ParkingRecord b, SortCriterion criterion)
        {
            switch (criterion)
            {
                case SortCriterion.FinalFeeDesc:
                    return b.FinalFee.CompareTo(a.FinalFee); // Büyükten küçüğe ücret
                case SortCriterion.DurationDesc:
                    return b.DurationHours.CompareTo(a.DurationHours); // Büyükten küçüğe süre
                case SortCriterion.ReceiptIdAsc:
                default:
                    return a.ReceiptId.CompareTo(b.ReceiptId); // Küçükten büyüğe Fiş ID (Binary Search için)
            }
        }

        // 1. QUICKSORT ALGORİTMASI (O(n log n) ortalama)
        public static SortMetrics QuickSort(ParkingRecord[] array, SortCriterion criterion)
        {
            long comparisons = 0;
            Stopwatch sw = Stopwatch.StartNew();

            if (array != null && array.Length > 1)
                QuickSortRecursive(array, 0, array.Length - 1, criterion, ref comparisons);

            sw.Stop();
            return new SortMetrics
            {
                AlgorithmName = "QuickSort",
                Comparisons = comparisons,
                ElapsedMs = sw.Elapsed.TotalMilliseconds
            };
        }

        private static void QuickSortRecursive(ParkingRecord[] arr, int low, int high, SortCriterion criterion, ref long comparisons)
        {
            if (low < high)
            {
                int pivotIndex = Partition(arr, low, high, criterion, ref comparisons);
                QuickSortRecursive(arr, low, pivotIndex - 1, criterion, ref comparisons);
                QuickSortRecursive(arr, pivotIndex + 1, high, criterion, ref comparisons);
            }
        }

        private static int Partition(ParkingRecord[] arr, int low, int high, SortCriterion criterion, ref long comparisons)
        {
            ParkingRecord pivot = arr[high];
            int i = low - 1;

            for (int j = low; j < high; j++)
            {
                comparisons++;
                if (CompareRecords(arr[j], pivot, criterion) <= 0)
                {
                    i++;
                    ParkingRecord temp = arr[i];
                    arr[i] = arr[j];
                    arr[j] = temp;
                }
            }

            ParkingRecord swapTemp = arr[i + 1];
            arr[i + 1] = arr[high];
            arr[high] = swapTemp;
            return i + 1;
        }

        // 2. MERGESORT ALGORİTMASI (O(n log n) en kötü durum garantili)
        public static SortMetrics MergeSort(ParkingRecord[] array, SortCriterion criterion)
        {
            long comparisons = 0;
            Stopwatch sw = Stopwatch.StartNew();

            if (array != null && array.Length > 1)
            {
                ParkingRecord[] temp = new ParkingRecord[array.Length];
                MergeSortRecursive(array, temp, 0, array.Length - 1, criterion, ref comparisons);
            }

            sw.Stop();
            return new SortMetrics
            {
                AlgorithmName = "MergeSort",
                Comparisons = comparisons,
                ElapsedMs = sw.Elapsed.TotalMilliseconds
            };
        }

        private static void MergeSortRecursive(ParkingRecord[] arr, ParkingRecord[] temp, int left, int right, SortCriterion criterion, ref long comparisons)
        {
            if (left >= right) return;

            int mid = left + (right - left) / 2;
            MergeSortRecursive(arr, temp, left, mid, criterion, ref comparisons);
            MergeSortRecursive(arr, temp, mid + 1, right, criterion, ref comparisons);
            Merge(arr, temp, left, mid, right, criterion, ref comparisons);
        }

        private static void Merge(ParkingRecord[] arr, ParkingRecord[] temp, int left, int mid, int right, SortCriterion criterion, ref long comparisons)
        {
            for (int idx = left; idx <= right; idx++)
                temp[idx] = arr[idx];

            int i = left;
            int j = mid + 1;
            int k = left;

            while (i <= mid && j <= right)
            {
                comparisons++;
                if (CompareRecords(temp[i], temp[j], criterion) <= 0)
                    arr[k++] = temp[i++];
                else
                    arr[k++] = temp[j++];
            }

            while (i <= mid)
                arr[k++] = temp[i++];
        }
    }
}