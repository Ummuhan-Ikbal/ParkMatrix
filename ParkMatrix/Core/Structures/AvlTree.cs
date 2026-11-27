using System;
using ParkMatrix.Core.Models;

namespace ParkMatrix.Core.Structures
{
    public class AvlNode
    {
        public Vehicle Data;
        public AvlNode Left;
        public AvlNode Right;
        public int Height;

        public AvlNode(Vehicle data)
        {
            Data = data;
            Height = 1;
        }
    }

    public class AvlTree
    {
        private AvlNode root;
        public int Count { get; private set; }
        public int TotalRotations { get; private set; }

        public int GetTreeHeight() => GetHeight(root);

        private int GetHeight(AvlNode node) => node == null ? 0 : node.Height;

        private int GetBalanceFactor(AvlNode node) => node == null ? 0 : GetHeight(node.Left) - GetHeight(node.Right);

        // Sağ Rotasyon (LL Dengesizliği Çözümü)
        private AvlNode RotateRight(AvlNode y)
        {
            AvlNode x = y.Left;
            AvlNode T2 = x.Right;

            x.Right = y;
            y.Left = T2;

            y.Height = Math.Max(GetHeight(y.Left), GetHeight(y.Right)) + 1;
            x.Height = Math.Max(GetHeight(x.Left), GetHeight(x.Right)) + 1;

            TotalRotations++;
            return x;
        }

        // Sol Rotasyon (RR Dengesizliği Çözümü)
        private AvlNode RotateLeft(AvlNode x)
        {
            AvlNode y = x.Right;
            AvlNode T2 = y.Left;

            y.Left = x;
            x.Right = T2;

            x.Height = Math.Max(GetHeight(x.Left), GetHeight(x.Right)) + 1;
            y.Height = Math.Max(GetHeight(y.Left), GetHeight(y.Right)) + 1;

            TotalRotations++;
            return y;
        }

        // O(log n) Arama
        public Vehicle Search(string plate)
        {
            AvlNode current = root;
            while (current != null)
            {
                int cmp = string.Compare(plate, current.Data.PlateNumber, StringComparison.OrdinalIgnoreCase);
                if (cmp == 0) return current.Data;
                current = cmp < 0 ? current.Left : current.Right;
            }
            return null;
        }

        // O(log n) Ekleme
        public void Insert(Vehicle vehicle)
        {
            root = InsertRecursive(root, vehicle);
        }

        private AvlNode InsertRecursive(AvlNode node, Vehicle vehicle)
        {
            if (node == null)
            {
                Count++;
                return new AvlNode(vehicle);
            }

            int cmp = string.Compare(vehicle.PlateNumber, node.Data.PlateNumber, StringComparison.OrdinalIgnoreCase);
            if (cmp < 0)
                node.Left = InsertRecursive(node.Left, vehicle);
            else if (cmp > 0)
                node.Right = InsertRecursive(node.Right, vehicle);
            else
                return node; // Aynı plaka tekrar eklenmez

            node.Height = 1 + Math.Max(GetHeight(node.Left), GetHeight(node.Right));
            int balance = GetBalanceFactor(node);

            // Sol-Sol (LL)
            if (balance > 1 && string.Compare(vehicle.PlateNumber, node.Left.Data.PlateNumber, StringComparison.OrdinalIgnoreCase) < 0)
                return RotateRight(node);

            // Sağ-Sağ (RR)
            if (balance < -1 && string.Compare(vehicle.PlateNumber, node.Right.Data.PlateNumber, StringComparison.OrdinalIgnoreCase) > 0)
                return RotateLeft(node);

            // Sol-Sağ (LR)
            if (balance > 1 && string.Compare(vehicle.PlateNumber, node.Left.Data.PlateNumber, StringComparison.OrdinalIgnoreCase) > 0)
            {
                node.Left = RotateLeft(node.Left);
                return RotateRight(node);
            }

            // Sağ-Sol (RL)
            if (balance < -1 && string.Compare(vehicle.PlateNumber, node.Right.Data.PlateNumber, StringComparison.OrdinalIgnoreCase) < 0)
            {
                node.Right = RotateRight(node.Right);
                return RotateLeft(node);
            }

            return node;
        }

        // O(log n) Silme
        public bool Delete(string plate)
        {
            int prevCount = Count;
            root = DeleteRecursive(root, plate);
            return Count < prevCount;
        }

        private AvlNode DeleteRecursive(AvlNode node, string plate)
        {
            if (node == null) return null;

            int cmp = string.Compare(plate, node.Data.PlateNumber, StringComparison.OrdinalIgnoreCase);
            if (cmp < 0)
            {
                node.Left = DeleteRecursive(node.Left, plate);
            }
            else if (cmp > 0)
            {
                node.Right = DeleteRecursive(node.Right, plate);
            }
            else
            {
                // Tek çocuk veya yaprak düğüm
                if (node.Left == null || node.Right == null)
                {
                    AvlNode temp = node.Left ?? node.Right;
                    Count--;
                    node = temp;
                }
                else
                {
                    // İki çocuklu düğüm: Sağ alt ağacın en küçüğünü (In-order successor) al
                    AvlNode successor = GetMinValueNode(node.Right);
                    node.Data = successor.Data;
                    node.Right = DeleteRecursive(node.Right, successor.Data.PlateNumber);
                }
            }

            if (node == null) return null;

            node.Height = 1 + Math.Max(GetHeight(node.Left), GetHeight(node.Right));
            int balance = GetBalanceFactor(node);

            // Dengeleme kontrolleri
            if (balance > 1 && GetBalanceFactor(node.Left) >= 0)
                return RotateRight(node);

            if (balance > 1 && GetBalanceFactor(node.Left) < 0)
            {
                node.Left = RotateLeft(node.Left);
                return RotateRight(node);
            }

            if (balance < -1 && GetBalanceFactor(node.Right) <= 0)
                return RotateLeft(node);

            if (balance < -1 && GetBalanceFactor(node.Right) > 0)
            {
                node.Right = RotateRight(node.Right);
                return RotateLeft(node);
            }

            return node;
        }

        private AvlNode GetMinValueNode(AvlNode node)
        {
            AvlNode current = node;
            while (current.Left != null)
                current = current.Left;
            return current;
        }

        // Tüm araçları plakaya göre alfabetik (In-Order) dizi olarak döner
        public Vehicle[] GetAllSorted()
        {
            Vehicle[] result = new Vehicle[Count];
            int index = 0;
            InOrderFill(root, result, ref index);
            return result;
        }

        private void InOrderFill(AvlNode node, Vehicle[] arr, ref int index)
        {
            if (node == null) return;
            InOrderFill(node.Left, arr, ref index);
            arr[index++] = node.Data;
            InOrderFill(node.Right, arr, ref index);
        }
    }
}