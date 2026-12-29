using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace KomnataPamyati
{
    // Классы повторяют структуру JSON-файлов (JsonUtility читает только поля)
    [Serializable] public class ItemData { public int id; public string name; public string[] synonyms; public string image; public string[] riddles; }
    [Serializable] public class ItemList { public ItemData[] items; }
    [Serializable] public class Point { public int x; public int y; }
    [Serializable] public class LevelData { public int level; public int[] itemIds; public Point[] positions; public Point[] hidingSpots; public float placeSeconds; public float monsterSpeed; }
    [Serializable] public class LevelList { public LevelData[] levels; }
    [Serializable] public class BestScore { public int level; public int score; }
    [Serializable] public class Progress { public int version = 1; public List<int> completedLevels = new List<int>(); public List<BestScore> bestScores = new List<BestScore>(); }
    [Serializable] public class Settings { public float music = 0.7f; public float sounds = 0.7f; public bool fullscreen = true; }

    public static class Content
    {
        public static ItemData[] Items { get; private set; }
        public static LevelData[] Levels { get; private set; }

        public static void Load(string folder)
        {
            Items = JsonUtility.FromJson<ItemList>(File.ReadAllText(Path.Combine(folder, "items.json"))).items;
            Levels = JsonUtility.FromJson<LevelList>(File.ReadAllText(Path.Combine(folder, "levels.json"))).levels;
        }

        public static ItemData Item(int id) { return Array.Find(Items, i => i.id == id); }
    }
}
