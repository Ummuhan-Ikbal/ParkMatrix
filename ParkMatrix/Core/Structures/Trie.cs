using System;

namespace ParkMatrix.Core.Structures
{
    public class TrieNode
    {
        // 0-25: A-Z harfleri, 26-35: 0-9 rakamları
        public TrieNode[] Children = new TrieNode[36];
        public bool IsEndOfPlate;
        public string FullPlate;
        public string SpotCode;
        public int PrefixCount;
    }

    public class Trie
    {
        private readonly TrieNode root = new TrieNode();

        private int CharToIndex(char ch)
        {
            if (ch >= 'A' && ch <= 'Z') return ch - 'A';
            if (ch >= '0' && ch <= '9') return 26 + (ch - '0');
            return -1;
        }

        private string Normalize(string input)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;
            char[] buffer = new char[input.Length];
            int len = 0;
            for (int i = 0; i < input.Length; i++)
            {
                char upper = char.ToUpperInvariant(input[i]);
                if ((upper >= 'A' && upper <= 'Z') || (upper >= '0' && upper <= '9'))
                {
                    buffer[len++] = upper;
                }
            }
            return new string(buffer, 0, len);
        }

        // O(L) Plaka Ekleme
        public void Insert(string plate, string spotCode)
        {
            string clean = Normalize(plate);
            if (clean.Length == 0) return;

            TrieNode current = root;
            for (int i = 0; i < clean.Length; i++)
            {
                int idx = CharToIndex(clean[i]);
                if (idx == -1) continue;

                if (current.Children[idx] == null)
                    current.Children[idx] = new TrieNode();

                current = current.Children[idx];
                current.PrefixCount++;
            }

            current.IsEndOfPlate = true;
            current.FullPlate = plate.Trim().ToUpperInvariant();
            current.SpotCode = spotCode;
        }

        // O(L) Plaka Silme
        public void Remove(string plate)
        {
            string clean = Normalize(plate);
            if (clean.Length == 0) return;

            TrieNode current = root;
            for (int i = 0; i < clean.Length; i++)
            {
                int idx = CharToIndex(clean[i]);
                if (idx == -1 || current.Children[idx] == null) return;
                current = current.Children[idx];
                if (current.PrefixCount > 0) current.PrefixCount--;
            }

            current.IsEndOfPlate = false;
            current.FullPlate = null;
            current.SpotCode = null;
        }

        // Girilen ön eke (prefix) uyan aktif araçları döner
        public string[] GetSuggestions(string prefix, int maxResults = 6)
        {
            string clean = Normalize(prefix);
            TrieNode current = root;

            for (int i = 0; i < clean.Length; i++)
            {
                int idx = CharToIndex(clean[i]);
                if (idx == -1 || current.Children[idx] == null)
                    return new string[0];

                current = current.Children[idx];
            }

            string[] results = new string[maxResults];
            int foundCount = 0;
            CollectPlates(current, results, ref foundCount, maxResults);

            string[] trimmed = new string[foundCount];
            for (int i = 0; i < foundCount; i++)
                trimmed[i] = results[i];

            return trimmed;
        }

        private void CollectPlates(TrieNode node, string[] results, ref int foundCount, int maxResults)
        {
            if (node == null || foundCount >= maxResults) return;

            if (node.IsEndOfPlate && !string.IsNullOrEmpty(node.FullPlate))
            {
                results[foundCount++] = $"{node.FullPlate}  [{node.SpotCode}]";
            }

            for (int i = 0; i < 36 && foundCount < maxResults; i++)
            {
                if (node.Children[i] != null && node.Children[i].PrefixCount > 0)
                {
                    CollectPlates(node.Children[i], results, ref foundCount, maxResults);
                }
            }
        }
    }
}