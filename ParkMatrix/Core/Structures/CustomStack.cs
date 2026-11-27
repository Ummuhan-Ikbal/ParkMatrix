using ParkMatrix.Core.Models;

namespace ParkMatrix.Core.Structures
{
    public class StackNode
    {
        public ParkAction Data;
        public StackNode Next;

        public StackNode(ParkAction data)
        {
            Data = data;
            Next = null;
        }
    }

    public class CustomStack
    {
        private StackNode top;
        public int Count { get; private set; }

        // O(1) Yığının tepesine ekleme
        public void Push(ParkAction action)
        {
            StackNode newNode = new StackNode(action);
            newNode.Next = top;
            top = newNode;
            Count++;
        }

        // O(1) Yığının tepesinden çıkarma
        public ParkAction Pop()
        {
            if (top == null) return null;

            ParkAction data = top.Data;
            top = top.Next;
            Count--;
            return data;
        }

        // O(1) Tepedeki elemanı görme
        public ParkAction Peek()
        {
            return top?.Data;
        }

        public void Clear()
        {
            top = null;
            Count = 0;
        }
    }
}