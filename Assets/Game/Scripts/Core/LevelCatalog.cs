using UnityEngine;

namespace CompressionFactory
{
    public class LevelDef
    {
        public string Title;
        public string Sequence;
        public bool Rle, Huffman;

        public LevelDef(string title, string sequence, bool rle, bool huffman)
        {
            Title = title;
            Sequence = sequence;
            Rle = rle;
            Huffman = huffman;
        }

        public string Topic => Rle && Huffman ? "RLE + HUFFMAN" : Rle ? "RLE" : "HUFFMAN";

        public StageKind[] Stages
        {
            get
            {
                var list = new System.Collections.Generic.List<StageKind>();
                if (Rle) list.Add(StageKind.Rle);
                if (Huffman) list.AddRange(new[] { StageKind.Count, StageKind.Tree, StageKind.Codes });
                return list.ToArray();
            }
        }
    }

    // 1: samo RLE, 2-3: sam Huffman, 4: obie metody na tych samych danych.
    public static class LevelCatalog
    {
        public static readonly LevelDef[] Levels =
        {
            new LevelDef("Długie serie", "AAAAABBBCCCCCCCADDDDBBBBC", true, false),
            new LevelDef("Rzadkie i częste", "AABACABDAACB", false, true),
            new LevelDef("Sześć symboli", "ABACABDAEBACFABDAECAB", false, true),
            new LevelDef("Inwentaryzacja", "AAAAAAAAABBBBCCDAAAEEBBBBBBFFFCCCCDDDEAA", true, true),
        };
    }

    public static class Progress
    {
        const string Key = "cf2_stars_";
        const string LessonKey = "cf2_lesson_";
        public const int MaxLives = 3;

        public static bool SeenLesson(StageKind kind) => PlayerPrefs.GetInt(LessonKey + kind, 0) == 1;

        public static void MarkLesson(StageKind kind)
        {
            PlayerPrefs.SetInt(LessonKey + kind, 1);
            PlayerPrefs.Save();
        }

        public static int GetStars(int level) => PlayerPrefs.GetInt(Key + level, 0);

        public static int TotalStars()
        {
            int sum = 0;
            for (int i = 0; i < LevelCatalog.Levels.Length; i++) sum += GetStars(i);
            return sum;
        }

        // Pierwszy poziom bez gwiazdek - podpowiedź, gdzie grać dalej (wszystkie są odblokowane).
        public static int NextRecommended()
        {
            for (int i = 0; i < LevelCatalog.Levels.Length; i++)
                if (GetStars(i) == 0) return i;
            return -1;
        }

        public static void Submit(int level, int stars)
        {
            if (stars > GetStars(level))
            {
                PlayerPrefs.SetInt(Key + level, stars);
                PlayerPrefs.Save();
            }
        }

        public static void ResetAll()
        {
            for (int i = 0; i < LevelCatalog.Levels.Length; i++) PlayerPrefs.DeleteKey(Key + i);
            foreach (StageKind k in System.Enum.GetValues(typeof(StageKind))) PlayerPrefs.DeleteKey(LessonKey + k);
            PlayerPrefs.Save();
        }

        public static int StarsForMistakes(int mistakes) => Mathf.Clamp(MaxLives - mistakes, 1, 3);
    }
}
