using System;
using ParkMatrix.Core.Models;

namespace ParkMatrix.Core.Structures
{
    public class MemberAvlNode
    {
        public string Key;
        public Member Data;
        public MemberAvlNode Left;
        public MemberAvlNode Right;
        public int Height;

        public MemberAvlNode(string key, Member data)
        {
            Key = key;
            Data = data;
            Height = 1;
        }
    }

    public class MemberAvlIndex
    {
        private MemberAvlNode root;
        public int Count { get; private set; }

        private int GetHeight(MemberAvlNode n) => n == null ? 0 : n.Height;
        private int GetBalance(MemberAvlNode n) => n == null ? 0 : GetHeight(n.Left) - GetHeight(n.Right);

        private MemberAvlNode RotateRight(MemberAvlNode y)
        {
            MemberAvlNode x = y.Left;
            MemberAvlNode T2 = x.Right;
            x.Right = y;
            y.Left = T2;
            y.Height = Math.Max(GetHeight(y.Left), GetHeight(y.Right)) + 1;
            x.Height = Math.Max(GetHeight(x.Left), GetHeight(x.Right)) + 1;
            return x;
        }

        private MemberAvlNode RotateLeft(MemberAvlNode x)
        {
            MemberAvlNode y = x.Right;
            MemberAvlNode T2 = y.Left;
            y.Left = x;
            x.Right = T2;
            x.Height = Math.Max(GetHeight(x.Left), GetHeight(x.Right)) + 1;
            y.Height = Math.Max(GetHeight(y.Left), GetHeight(y.Right)) + 1;
            return y;
        }

        public void Insert(string key, Member member)
        {
            root = InsertRec(root, key, member);
        }

        private MemberAvlNode InsertRec(MemberAvlNode node, string key, Member member)
        {
            if (node == null)
            {
                Count++;
                return new MemberAvlNode(key, member);
            }

            int cmp = string.Compare(key, node.Key, StringComparison.OrdinalIgnoreCase);
            if (cmp < 0) node.Left = InsertRec(node.Left, key, member);
            else if (cmp > 0) node.Right = InsertRec(node.Right, key, member);
            else
            {
                node.Data = member;
                return node;
            }

            node.Height = 1 + Math.Max(GetHeight(node.Left), GetHeight(node.Right));
            int balance = GetBalance(node);

            if (balance > 1 && string.Compare(key, node.Left.Key, StringComparison.OrdinalIgnoreCase) < 0)
                return RotateRight(node);
            if (balance < -1 && string.Compare(key, node.Right.Key, StringComparison.OrdinalIgnoreCase) > 0)
                return RotateLeft(node);
            if (balance > 1 && string.Compare(key, node.Left.Key, StringComparison.OrdinalIgnoreCase) > 0)
            {
                node.Left = RotateLeft(node.Left);
                return RotateRight(node);
            }
            if (balance < -1 && string.Compare(key, node.Right.Key, StringComparison.OrdinalIgnoreCase) < 0)
            {
                node.Right = RotateRight(node.Right);
                return RotateLeft(node);
            }

            return node;
        }

        public Member Search(string key)
        {
            MemberAvlNode current = root;
            while (current != null)
            {
                int cmp = string.Compare(key, current.Key, StringComparison.OrdinalIgnoreCase);
                if (cmp == 0) return current.Data;
                current = cmp < 0 ? current.Left : current.Right;
            }
            return null;
        }

        public Member[] ToArray()
        {
            Member[] arr = new Member[Count];
            int idx = 0;
            InOrder(root, arr, ref idx);
            return arr;
        }

        private void InOrder(MemberAvlNode node, Member[] arr, ref int idx)
        {
            if (node == null) return;
            InOrder(node.Left, arr, ref idx);
            arr[idx++] = node.Data;
            InOrder(node.Right, arr, ref idx);
        }
    }

    // Hem Kullanıcı Adı hem Plaka üzerinden O(log m) arama sağlayan Üye Dizini
    public class MemberDirectory
    {
        private readonly MemberAvlIndex byUsername = new MemberAvlIndex();
        private readonly MemberAvlIndex byPlate = new MemberAvlIndex();

        public int Count => byUsername.Count;

        public void RegisterMember(Member member)
        {
            byUsername.Insert(member.Username, member);
            byPlate.Insert(member.PlateNumber, member);
        }

        public Member Authenticate(string username, string password)
        {
            Member m = byUsername.Search(username.Trim().ToLowerInvariant());
            if (m != null && m.Password == password)
                return m;
            return null;
        }

        public Member FindByUsername(string username) => byUsername.Search(username.Trim().ToLowerInvariant());
        public Member FindByPlate(string plate) => byPlate.Search(plate.Trim().ToUpperInvariant());
        public Member[] GetAllMembers() => byUsername.ToArray();
    }
}