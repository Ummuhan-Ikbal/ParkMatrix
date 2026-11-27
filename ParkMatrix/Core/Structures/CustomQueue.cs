using System;

namespace ParkMatrix.Core.Structures
{
    public class QueueNode
    {
        public string PlateNumber;
        public DateTime EnqueueTime;
        public QueueNode Next;

        public QueueNode(string plateNumber)
        {
            PlateNumber = plateNumber;
            EnqueueTime = DateTime.Now;
            Next = null;
        }
    }

    public class CustomQueue
    {
        private QueueNode front;
        private QueueNode rear;
        public int Count { get; private set; }

        // O(1) Kuyruğun sonuna eleman ekleme
        public void Enqueue(string plate)
        {
            QueueNode newNode = new QueueNode(plate);
            if (rear == null)
            {
                front = rear = newNode;
            }
            else
            {
                rear.Next = newNode;
                rear = newNode;
            }
            Count++;
        }

        // O(1) Kuyruğun başından eleman çıkarma
        public string Dequeue()
        {
            if (front == null) return null;

            string plate = front.PlateNumber;
            front = front.Next;

            if (front == null)
                rear = null;

            Count--;
            return plate;
        }

        // O(1) Baştaki elemanı çıkarmadan görme
        public string Peek()
        {
            return front?.PlateNumber;
        }

        // Kuyrukta aynı plaka zaten bekliyor mu kontrolü
        public bool Contains(string plate)
        {
            QueueNode current = front;
            while (current != null)
            {
                if (string.Equals(current.PlateNumber, plate, StringComparison.OrdinalIgnoreCase))
                    return true;
                current = current.Next;
            }
            return false;
        }

        // Arayüzde sırayı göstermek için diziye aktarır
        public string[] ToArray()
        {
            string[] arr = new string[Count];
            QueueNode current = front;
            int idx = 0;
            while (current != null)
            {
                arr[idx++] = current.PlateNumber;
                current = current.Next;
            }
            return arr;
        }
    }
}