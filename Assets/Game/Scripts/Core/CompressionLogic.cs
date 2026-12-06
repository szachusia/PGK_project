using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CompressionFactory
{
    public readonly struct Run
    {
        public readonly char Symbol;
        public readonly int Count;

        public Run(char symbol, int count)
        {
            Symbol = symbol;
            Count = count;
        }

        // Zapis jak w prototypie: serię długości 1 zapisujemy samą literą ("C" zamiast "1C").
        public override string ToString() => Count == 1 ? Symbol.ToString() : $"{Count}{Symbol}";
    }

    public static class Rle
    {
        public static List<Run> Encode(string sequence)
        {
            var runs = new List<Run>();
            int i = 0;
            while (i < sequence.Length)
            {
                int j = i;
                while (j < sequence.Length && sequence[j] == sequence[i]) j++;
                runs.Add(new Run(sequence[i], j - i));
                i = j;
            }
            return runs;
        }

        public static string ToText(IEnumerable<Run> runs) => string.Concat(runs.Select(r => r.ToString()));
    }

    public class HuffNode
    {
        public int Id;
        public char Symbol;
        public int Weight;
        public HuffNode Left;
        public HuffNode Right;
        public HuffNode Parent;

        public bool IsLeaf => Left == null && Right == null;
        public int Height => IsLeaf ? 0 : 1 + Math.Max(Left.Height, Right.Height);

        public IEnumerable<HuffNode> LeavesInOrder()
        {
            if (IsLeaf)
            {
                yield return this;
                yield break;
            }
            foreach (var n in Left.LeavesInOrder()) yield return n;
            foreach (var n in Right.LeavesInOrder()) yield return n;
        }

        public IEnumerable<HuffNode> AllNodes()
        {
            yield return this;
            if (IsLeaf) yield break;
            foreach (var n in Left.AllNodes()) yield return n;
            foreach (var n in Right.AllNodes()) yield return n;
        }

        public int Depth
        {
            get
            {
                int d = 0;
                for (var p = Parent; p != null; p = p.Parent) d++;
                return d;
            }
        }
    }

    public static class Huffman
    {
        public static SortedDictionary<char, int> Count(string sequence)
        {
            var counts = new SortedDictionary<char, int>();
            foreach (char c in sequence)
            {
                counts.TryGetValue(c, out int n);
                counts[c] = n + 1;
            }
            return counts;
        }

        // Poprawne połączenie = wagi wybranych paczek to dwie najmniejsze wagi w puli (remisy dozwolone).
        public static bool IsValidMerge(IEnumerable<HuffNode> pool, HuffNode a, HuffNode b, out int min1, out int min2)
        {
            var weights = pool.Select(n => n.Weight).OrderBy(w => w).ToList();
            min1 = weights[0];
            min2 = weights[1];
            int lo = Math.Min(a.Weight, b.Weight);
            int hi = Math.Max(a.Weight, b.Weight);
            return lo == min1 && hi == min2;
        }

        // Lżejsza paczka idzie na lewo (bit 0), cięższa na prawo (bit 1). Przy remisie decyduje kolejność wyboru.
        public static HuffNode Merge(HuffNode first, HuffNode second, int id)
        {
            var left = second.Weight < first.Weight ? second : first;
            var right = left == first ? second : first;
            var parent = new HuffNode { Id = id, Weight = left.Weight + right.Weight, Left = left, Right = right };
            left.Parent = parent;
            right.Parent = parent;
            return parent;
        }

        public static Dictionary<char, string> Codes(HuffNode root)
        {
            var codes = new Dictionary<char, string>();
            if (root.IsLeaf)
            {
                codes[root.Symbol] = "0";
                return codes;
            }
            Walk(root, "", codes);
            return codes;
        }

        static void Walk(HuffNode node, string prefix, Dictionary<char, string> codes)
        {
            if (node.IsLeaf)
            {
                codes[node.Symbol] = prefix;
                return;
            }
            Walk(node.Left, prefix + "0", codes);
            Walk(node.Right, prefix + "1", codes);
        }

        public static string Encode(string sequence, IReadOnlyDictionary<char, string> codes, string separator = "")
        {
            var sb = new StringBuilder();
            for (int i = 0; i < sequence.Length; i++)
            {
                if (i > 0) sb.Append(separator);
                sb.Append(codes[sequence[i]]);
            }
            return sb.ToString();
        }

        public static int EncodedBits(string sequence, IReadOnlyDictionary<char, string> codes) =>
            sequence.Sum(c => codes[c].Length);

        public static int FixedBitsPerSymbol(int distinctSymbols) =>
            Math.Max(1, (int)Math.Ceiling(Math.Log(distinctSymbols, 2)));
    }
}
