using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace KomnataPamyati
{
    public enum Phase { Search, Vanishing, Placement, Chase, Won, Lost }

    // Одна попытка прохождения уровня. Здесь все правила игры, без отрисовки.
    // Координаты в клетках, начало в левом верхнем углу комнаты.
    public class Session
    {
        public const int Width = 16, Height = 10;
        public const float PlayerSpeed = 4f, Reach = 1.5f, SightRange = 5f;

        public readonly LevelData Level;
        public readonly ItemData[] Items;
        public Phase Phase { get; private set; }

        public readonly Vector2Int[] Places;   // где лежит каждый предмет
        public readonly bool[] Found;
        public readonly string[] Answers;      // что вписано в ячейку на месте предмета
        readonly int[] riddle;                 // номер текущей загадки предмета
        int[] order;                           // порядок загадок
        int step;
        bool riddleMistake;                    // игрок не узнаёт о ней до проверки
        public int Pending { get; private set; } // предмет после первого нажатия, -1 если нет

        public float TimeLeft { get; private set; }
        public string Message { get; private set; }
        float messageLeft;

        public Vector2 Player = new Vector2(7.5f, 5.5f);
        public Vector2 Monster, Facing;
        public bool Hidden { get; private set; }
        public float MonsterDelay { get; private set; }
        public float SearchLeft { get; private set; }
        public int Chases { get; private set; }
        public int Score { get { return Rules.Score(Items.Length, Chases); } }

        bool witnessed;
        Vector2Int hideSpot;
        Vector2 target;
        readonly System.Random random;

        public Session(LevelData level, int seed)
        {
            Level = level;
            random = new System.Random(seed);
            Items = level.itemIds.Select(Content.Item).ToArray();
            Places = new Vector2Int[Items.Length];
            Found = new bool[Items.Length];
            Answers = new string[Items.Length];
            riddle = Enumerable.Repeat(-1, Items.Length).ToArray();
            Shuffle();
        }

        public int Step { get { return step; } }
        public int Current { get { return order[step]; } }
        public string Riddle { get { return Items[Current].riddles[riddle[Current]]; } }

        // Новые места, новые загадки, пустые ячейки
        void Shuffle()
        {
            var pool = Level.positions.Select(p => new Vector2Int(p.x, p.y)).OrderBy(_ => random.Next()).ToList();
            for (int i = 0; i < Items.Length; i++)
            {
                // по возможности не кладём предмет на прежнее место
                int k = pool.FindIndex(p => p != Places[i]);
                if (k < 0) k = 0;
                Places[i] = pool[k];
                pool.RemoveAt(k);

                int next = random.Next(Items[i].riddles.Length);
                if (next == riddle[i]) next = (next + 1) % Items[i].riddles.Length;
                riddle[i] = next;
                Found[i] = false;
                Answers[i] = "";
            }
            order = Enumerable.Range(0, Items.Length).OrderBy(_ => random.Next()).ToArray();
            step = 0;
            Pending = -1;
            riddleMistake = false;
            Hidden = false;
            Phase = Phase.Search;
        }

        public static Vector2 Center(Vector2Int c) { return new Vector2(c.x + 0.5f, c.y + 0.5f); }
        public bool Near(Vector2Int c) { return Vector2.Distance(Player, Center(c)) <= Reach; }

        public bool Blocked(int x, int y)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height) return true;
            return Level.hidingSpots.Any(s => s.x == x && s.y == y);
        }

        void Say(string text) { Message = text; messageLeft = 2f; }

        public void Select(int item)
        {
            if (Phase != Phase.Search || !Near(Places[item])) return;
            // первое нажатие только отмечает предмет, второе подтверждает выбор
            if (Pending != item) { Pending = item; Message = null; return; }
            Pending = -1;
            if (item != Current) riddleMistake = true;
            Found[item] = true;
            if (step + 1 < Items.Length) step++;
            else { Phase = Phase.Vanishing; TimeLeft = 3f; }
        }

        public void Submit(int item, string text)
        {
            if (Phase == Phase.Placement) Answers[item] = (text ?? "").Trim();
        }

        public void Check()
        {
            if (Phase != Phase.Placement) return;
            bool all = !riddleMistake;
            for (int i = 0; i < Items.Length; i++) all &= Rules.IsCorrect(Items[i], Answers[i]);
            if (all) { Phase = Phase.Won; return; }
            Phase = Phase.Chase;
            Chases++;
            Monster = new Vector2(7.5f, Height - 0.5f); // дверь
            Facing = new Vector2(0, -1);
            target = Player;
            MonsterDelay = 3f;
            witnessed = false;
        }

        public void Hide(Vector2Int spot)
        {
            if (Phase != Phase.Chase || Hidden || !Near(spot)) return;
            witnessed = MonsterDelay <= 0 && CanSee(Player);
            Hidden = true;
            hideSpot = spot;
            SearchLeft = 15f;
        }

        // Монстр видит на 5 клеток перед собой, мебель загораживает обзор
        public bool CanSee(Vector2 point)
        {
            var to = point - Monster;
            float d = to.magnitude;
            if (d > SightRange) return false;
            if (d > 0.01f && Vector2.Dot(to.normalized, Facing) < 0.5f) return false; // угол 120°
            for (float t = 0.2f; t < d; t += 0.2f)
            {
                var p = Monster + to.normalized * t;
                if (Blocked(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y))) return false;
            }
            return true;
        }

        public void Move(Vector2 direction, float dt)
        {
            if (Hidden || Phase == Phase.Won || Phase == Phase.Lost || direction.magnitude < 0.01f) return;
            var delta = direction.normalized * PlayerSpeed * dt;
            var x = new Vector2(Player.x + delta.x, Player.y);
            if (Free(x)) Player = x;
            var y = new Vector2(Player.x, Player.y + delta.y);
            if (Free(y)) Player = y;
        }

        bool Free(Vector2 p)
        {
            const float r = 0.3f;
            foreach (var dx in new[] { -r, r })
                foreach (var dy in new[] { -r, r })
                    if (Blocked(Mathf.FloorToInt(p.x + dx), Mathf.FloorToInt(p.y + dy))) return false;
            return true;
        }

        public void Tick(float dt)
        {
            if (messageLeft > 0 && (messageLeft -= dt) <= 0) Message = null;

            if (Phase == Phase.Vanishing && (TimeLeft -= dt) <= 0)
            {
                Phase = Phase.Placement;
                TimeLeft = Level.placeSeconds;
                Message = null;
            }
            else if (Phase == Phase.Placement && (TimeLeft -= dt) <= 0) Check();
            else if (Phase == Phase.Chase) Chase(dt);
        }

        void Chase(float dt)
        {
            if (MonsterDelay > 0) { MonsterDelay -= dt; return; }

            if (Hidden && !witnessed && (SearchLeft -= dt) <= 0)
            {
                Shuffle();
                Say("Монстр ушёл. Предметы перемешаны!");
                return;
            }

            if (Hidden && witnessed) target = Approach(hideSpot);
            else if (!Hidden && CanSee(Player)) target = Player;
            else if (Vector2.Distance(Monster, target) < 0.2f) target = RandomFree();

            var waypoint = NextStep(target);
            var to = waypoint - Monster;
            if (to.magnitude > 0.001f)
            {
                Facing = to.normalized;
                float way = Rules.MonsterSpeed(Level.monsterSpeed, Chases) * dt;
                Monster = to.magnitude <= way ? waypoint : Monster + Facing * way;
            }

            bool caughtHidden = Hidden && witnessed && Vector2.Distance(Monster, target) < 0.2f;
            bool caughtOpen = !Hidden && Vector2.Distance(Monster, Player) < 0.6f;
            if (caughtHidden || caughtOpen) Phase = Phase.Lost;
        }

        // Свободная клетка рядом с укрытием
        Vector2 Approach(Vector2Int spot)
        {
            var d = new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
            foreach (var s in d)
                if (!Blocked(spot.x + s.x, spot.y + s.y)) return Center(spot + s);
            return Center(spot);
        }

        Vector2 RandomFree()
        {
            while (true)
            {
                int x = random.Next(Width), y = random.Next(Height);
                if (!Blocked(x, y)) return Center(new Vector2Int(x, y));
            }
        }

        // Поиск в ширину от цели к монстру: возвращает следующую точку пути
        Vector2 NextStep(Vector2 goal)
        {
            var start = new Vector2Int(Mathf.FloorToInt(Monster.x), Mathf.FloorToInt(Monster.y));
            var end = new Vector2Int(Mathf.FloorToInt(goal.x), Mathf.FloorToInt(goal.y));
            if (start == end) return goal;
            var next = new Dictionary<Vector2Int, Vector2Int> { { end, end } };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(end);
            var d = new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                foreach (var s in d)
                {
                    var n = c + s;
                    if (next.ContainsKey(n) || Blocked(n.x, n.y)) continue;
                    next[n] = c;
                    if (n == start) return Center(c);
                    queue.Enqueue(n);
                }
            }
            return goal;
        }
    }
}
