using ParkMatrix.Core.Models;

namespace ParkMatrix.Core.Structures
{
    public class GuestPassNode
    {
        public string Key;          // Normalize edilmiş plaka
        public GuestPass Data;
        public GuestPassNode Next;  // Zincirleme (separate chaining)
    }

    // Plaka anahtarlı Hash Tablosu (zincirleme çözümlü, otomatik büyüyen).
    // Ziyaretçi kartı sorgusu giriş ekranında her denemede yapıldığı için ortalama O(1) arama sağlar.
    // Hash fonksiyonu: FNV-1a. Yük faktörü 0.75'i geçince kova sayısı 2'ye katlanır (rehash).
    public class GuestPassTable
    {
        private GuestPassNode[] buckets = new GuestPassNode[16];

        public int Count { get; private set; }
        public int Collisions { get; private set; }   // Dolu kovaya eklenen kayıt sayısı
        public int BucketCount => buckets.Length;
        public double LoadFactor => (double)Count / buckets.Length;

        // Boşluk ve işaretleri atar: "34 abc 123" == "34ABC123"
        private static string Normalize(string plate)
        {
            if (string.IsNullOrEmpty(plate)) return string.Empty;
            char[] buf = new char[plate.Length];
            int len = 0;
            for (int i = 0; i < plate.Length; i++)
            {
                char ch = char.ToUpperInvariant(plate[i]);
                if (char.IsLetterOrDigit(ch)) buf[len++] = ch;
            }
            return new string(buf, 0, len);
        }

        private static int Hash(string key, int size)
        {
            unchecked
            {
                uint h = 2166136261;
                for (int i = 0; i < key.Length; i++)
                {
                    h ^= key[i];
                    h *= 16777619;
                }
                return (int)(h % (uint)size);
            }
        }

        // Ekle veya güncelle: O(1) ortalama
        public void Put(GuestPass pass)
        {
            string key = Normalize(pass.PlateNumber);
            int idx = Hash(key, buckets.Length);

            GuestPassNode node = buckets[idx];
            while (node != null)
            {
                if (node.Key == key)
                {
                    node.Data = pass;   // Aynı plaka: kartı yenile
                    return;
                }
                node = node.Next;
            }

            InsertNode(buckets, new GuestPassNode { Key = key, Data = pass });
            Count++;
            if (LoadFactor > 0.75) Resize();
        }

        private void InsertNode(GuestPassNode[] table, GuestPassNode node)
        {
            int idx = Hash(node.Key, table.Length);
            if (table[idx] != null) Collisions++;
            node.Next = table[idx];
            table[idx] = node;
        }

        public GuestPass Find(string plate)
        {
            string key = Normalize(plate);
            if (key.Length == 0) return null;

            GuestPassNode node = buckets[Hash(key, buckets.Length)];
            while (node != null)
            {
                if (node.Key == key) return node.Data;
                node = node.Next;
            }
            return null;
        }

        public bool Remove(string plate)
        {
            string key = Normalize(plate);
            int idx = Hash(key, buckets.Length);

            GuestPassNode prev = null;
            GuestPassNode node = buckets[idx];
            while (node != null)
            {
                if (node.Key == key)
                {
                    if (prev == null) buckets[idx] = node.Next;
                    else prev.Next = node.Next;
                    Count--;
                    return true;
                }
                prev = node;
                node = node.Next;
            }
            return false;
        }

        // Rehash: tüm kayıtlar yeni (2x) tabloya yeniden dağıtılır
        private void Resize()
        {
            GuestPassNode[] old = buckets;
            GuestPassNode[] bigger = new GuestPassNode[old.Length * 2];
            Collisions = 0;

            for (int i = 0; i < old.Length; i++)
            {
                GuestPassNode node = old[i];
                while (node != null)
                {
                    GuestPassNode next = node.Next;
                    InsertNode(bigger, node);
                    node = next;
                }
            }
            buckets = bigger;
        }

        // Düzenlenme zamanına göre (yeniden eskiye) sıralı dizi
        public GuestPass[] ToArray()
        {
            GuestPass[] result = new GuestPass[Count];
            int n = 0;
            for (int i = 0; i < buckets.Length; i++)
            {
                GuestPassNode node = buckets[i];
                while (node != null)
                {
                    result[n++] = node.Data;
                    node = node.Next;
                }
            }

            // Basit insertion sort (kayıt sayısı küçük)
            for (int i = 1; i < result.Length; i++)
            {
                GuestPass key = result[i];
                int j = i - 1;
                while (j >= 0 && result[j].IssuedAt < key.IssuedAt)
                {
                    result[j + 1] = result[j];
                    j--;
                }
                result[j + 1] = key;
            }
            return result;
        }
    }
}