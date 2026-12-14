using ParkMatrix.Core.Models;

namespace ParkMatrix.Core.Structures
{
    public class ReservationMinHeap
    {
        private readonly List<Reservation> heap = new();
        public int Count => heap.Count;

        public Reservation? Peek() => heap.Count == 0 ? null : heap[0];

        public void Push(Reservation item)
        {
            heap.Add(item);
            HeapifyUp(heap.Count - 1);
        }

        public Reservation? Pop()
        {
            if (heap.Count == 0) return null;
            Reservation root = heap[0];
            Reservation last = heap[^1];
            heap.RemoveAt(heap.Count - 1);
            if (heap.Count > 0)
            {
                heap[0] = last;
                HeapifyDown(0);
            }
            return root;
        }

        private void HeapifyUp(int i)
        {
            while (i > 0)
            {
                int p = (i - 1) / 2;
                if (heap[i].GraceDeadline >= heap[p].GraceDeadline) break;
                (heap[i], heap[p]) = (heap[p], heap[i]);
                i = p;
            }
        }

        private void HeapifyDown(int i)
        {
            while (true)
            {
                int l = i * 2 + 1, r = i * 2 + 2, s = i;
                if (l < heap.Count && heap[l].GraceDeadline < heap[s].GraceDeadline) s = l;
                if (r < heap.Count && heap[r].GraceDeadline < heap[s].GraceDeadline) s = r;
                if (s == i) break;
                (heap[i], heap[s]) = (heap[s], heap[i]);
                i = s;
            }
        }
    }
}