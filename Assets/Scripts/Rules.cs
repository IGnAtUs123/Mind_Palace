using System;
using System.Linq;

namespace KomnataPamyati
{
    public static class Rules
    {
        public static string Normalize(string s)
        {
            if (s == null) return "";
            var words = s.ToLowerInvariant().Replace('ё', 'е').Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            return string.Join(" ", words);
        }

        public static bool IsCorrect(ItemData item, string answer)
        {
            var a = Normalize(answer);
            if (a.Length == 0) return false;
            return a == Normalize(item.name) || (item.synonyms != null && item.synonyms.Any(x => Normalize(x) == a));
        }

        public static int Score(int items, int chases) { return Math.Max(0, items * 100 - chases * 50); }

        // +10 % за каждое следующее преследование, но не более 3,8 клетки в секунду
        public static float MonsterSpeed(float baseSpeed, int chase)
        {
            return Math.Min(3.8f, baseSpeed * (float)Math.Pow(1.1, Math.Max(0, chase - 1)));
        }

        public static bool IsUnlocked(Progress p, int level)
        {
            int last = p.completedLevels.Count == 0 ? 0 : p.completedLevels.Max();
            return level >= 1 && level <= last + 1;
        }

        public static void Complete(Progress p, int level, int score)
        {
            if (!p.completedLevels.Contains(level)) p.completedLevels.Add(level);
            var best = p.bestScores.Find(b => b.level == level);
            if (best == null) p.bestScores.Add(new BestScore { level = level, score = score });
            else if (score > best.score) best.score = score;
        }
    }
}
