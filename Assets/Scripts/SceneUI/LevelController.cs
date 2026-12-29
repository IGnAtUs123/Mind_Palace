using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace KomnataPamyati
{
    // Связывает объекты сцены с правилами из Session
    public class LevelController : MonoBehaviour
    {
        [Header("Параметры уровня")]
        public int levelNumber = 1;
        public int[] itemIds = { 1, 3, 7, 9, 12 };
        public float placeSeconds = 125;
        public float monsterSpeed = 2.8f;

        [Header("Комната (16 x 10 клеток)")]
        public RectTransform room;
        public RectTransform itemPoints;
        public Button[] hidingSpots;
        public RectTransform player, monster;
        public ItemView itemPrefab;

        [Header("Интерфейс")]
        public Text header, hint;
        public Button checkButton, okButton;
        public GameObject inputPanel, pausePanel, resultPanel;
        public InputField nameInput;
        public Text resultText;
        public Button nextButton;

        Session session;
        readonly List<ItemView> items = new List<ItemView>();
        readonly HashSet<KeyCode> held = new HashSet<KeyCode>();
        int editing = -1;
        bool paused, finished;

        float Cell { get { return room.rect.width / Session.Width; } }

        void Start()
        {
            Content.Load(Application.streamingAssetsPath);
            var level = new LevelData
            {
                level = levelNumber,
                itemIds = itemIds,
                placeSeconds = placeSeconds,
                monsterSpeed = monsterSpeed,
                positions = itemPoints.Cast<RectTransform>().Select(ToCell).ToArray(),
                hidingSpots = hidingSpots.Select(b => ToCell((RectTransform)b.transform)).ToArray()
            };
            if (level.positions.Length < itemIds.Length)
            {
                Debug.LogError("Мест для предметов меньше, чем предметов");
                enabled = false;
                return;
            }
            session = new Session(level, System.Environment.TickCount);
            SpriteWalk.Attach(player, "player", 90);
            SpriteWalk.Attach(monster, "monster", 110);
            MusicPlayer.Chase = false;

            for (int i = 0; i < session.Items.Length; i++)
            {
                int index = i;
                var view = Instantiate(itemPrefab, room);
                view.Clicked = () => ClickItem(index);
                items.Add(view);
            }
            foreach (var button in hidingSpots)
            {
                var cell = ToCell((RectTransform)button.transform);
                button.onClick.AddListener(() => session.Hide(new Vector2Int(cell.x, cell.y)));
            }
            checkButton.onClick.AddListener(() => session.Check());
            okButton.onClick.AddListener(() => CloseInput(true));
            inputPanel.SetActive(false);
            pausePanel.SetActive(false);
            resultPanel.SetActive(false);
        }

        // Клетка, в которой стоит объект комнаты (отсчёт от левого верхнего угла)
        Point ToCell(RectTransform t)
        {
            Vector3 local = room.InverseTransformPoint(t.TransformPoint(t.rect.center));
            return new Point
            {
                x = Mathf.FloorToInt((local.x - room.rect.xMin) / Cell),
                y = Mathf.FloorToInt((room.rect.yMax - local.y) / Cell)
            };
        }

        void Place(RectTransform t, float x, float y)
        {
            t.anchorMin = t.anchorMax = new Vector2(0, 1);
            t.pivot = new Vector2(0.5f, 0.5f);
            t.anchoredPosition = new Vector2(x * Cell, -y * Cell);
        }

        void ClickItem(int i)
        {
            if (session.Phase == Phase.Search) session.Select(i);
            else if (session.Phase == Phase.Placement && editing < 0 && session.Near(session.Places[i]))
            {
                editing = i;
                held.Clear();
                inputPanel.SetActive(true);
                nameInput.text = session.Answers[i];
                nameInput.ActivateInputField();
            }
        }

        void CloseInput(bool keep)
        {
            if (editing < 0) return;
            if (keep) session.Submit(editing, nameInput.text);
            editing = -1;
            inputPanel.SetActive(false);
        }

        public void TogglePause()
        {
            paused = !paused;
            held.Clear();
            pausePanel.SetActive(paused);
            room.gameObject.SetActive(!paused);
        }

        public void Restart() { SceneManager.LoadScene("Level" + levelNumber); }
        public void Next() { SceneManager.LoadScene("Level" + (levelNumber + 1)); }
        public void ToLevels() { SceneManager.LoadScene("LevelSelect"); }
        public void ToMenu() { SceneManager.LoadScene("MainMenu"); }

        // События клавиатуры работают при любой настройке Input в проекте
        void OnGUI()
        {
            var e = Event.current;
            if (e.type == EventType.KeyUp) held.Remove(e.keyCode);
            if (e.type != EventType.KeyDown || finished) return;
            if (editing >= 0)
            {
                if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) CloseInput(true);
                else if (e.keyCode == KeyCode.Escape) CloseInput(false);
            }
            else if (e.keyCode == KeyCode.Escape) TogglePause();
            else if (e.keyCode != KeyCode.None) held.Add(e.keyCode);
        }

        void OnApplicationFocus(bool focus) { if (!focus) held.Clear(); }

        bool Key(KeyCode a, KeyCode b) { return held.Contains(a) || held.Contains(b); }

        void Update()
        {
            if (paused || finished) return;

            if (editing < 0)
            {
                var d = Vector2.zero;
                if (Key(KeyCode.A, KeyCode.LeftArrow)) d.x -= 1;
                if (Key(KeyCode.D, KeyCode.RightArrow)) d.x += 1;
                if (Key(KeyCode.W, KeyCode.UpArrow)) d.y -= 1;
                if (Key(KeyCode.S, KeyCode.DownArrow)) d.y += 1;
                session.Move(d, Time.deltaTime);
            }
            else if (session.TimeLeft <= 1f) CloseInput(true);

            session.Tick(Time.deltaTime);
            if (session.Phase != Phase.Placement) CloseInput(false);
            if (session.Phase == Phase.Won || session.Phase == Phase.Lost) Finish();
            else Refresh();
        }

        void Refresh()
        {
            var s = session;
            bool chase = s.Phase == Phase.Chase;
            MusicPlayer.Chase = chase;
            for (int i = 0; i < items.Count; i++)
            {
                var view = items[i];
                view.gameObject.SetActive(!chase);
                Place((RectTransform)view.transform, s.Places[i].x + 0.5f, s.Places[i].y + 0.5f);
                if (s.Phase == Phase.Placement)
                {
                    view.picture.sprite = null;
                    view.picture.color = Color.white;
                    view.caption.text = s.Answers[i] == "" ? "?" : s.Answers[i];
                    continue;
                }
                var item = s.Items[i];
                var sprite = Resources.Load<Sprite>("Items/item" + item.id);
                view.picture.sprite = sprite;
                view.picture.color = sprite != null ? Color.white : Color.HSVToRGB(item.id * 0.137f % 1f, 0.6f, 0.95f);
                if (s.Phase == Phase.Search && s.Pending == i) view.picture.color = Color.yellow;
                view.caption.text = view.Hovered && s.Near(s.Places[i]) ? item.name : s.Found[i] ? "✓" : "";
            }

            Place(player, s.Player.x, s.Player.y);
            player.gameObject.SetActive(!s.Hidden);
            monster.gameObject.SetActive(chase);
            if (chase) Place(monster, s.Monster.x, s.Monster.y);
            // игрок и монстр рисуются поверх предметов
            player.SetAsLastSibling();
            monster.SetAsLastSibling();

            checkButton.gameObject.SetActive(s.Phase == Phase.Placement);
            hint.text = s.Phase == Phase.Search && s.Pending >= 0 ? "Если уверен, то выбери предмет ещё раз" : s.Message ?? "";
            if (s.Phase == Phase.Search) header.text = "Загадка " + (s.Step + 1) + " из " + s.Items.Length + ": " + s.Riddle;
            else if (s.Phase == Phase.Vanishing) header.text = "Запоминайте! Предметы сейчас исчезнут…";
            else if (s.Phase == Phase.Placement) header.text = "Впишите названия. Осталось " + Mathf.CeilToInt(s.TimeLeft) + " с";
            else header.text = s.Hidden ? "Тихо…" : "Прячьтесь!";
        }

        void Finish()
        {
            finished = true;
            MusicPlayer.Chase = false;
            bool won = session.Phase == Phase.Won;
            if (won)
            {
                var progress = Store.Save.LoadProgress();
                Rules.Complete(progress, levelNumber, session.Score);
                Store.Save.SaveProgress(progress);
            }
            inputPanel.SetActive(false);
            resultPanel.SetActive(true);
            resultText.text = won ? "Уровень пройден!\nСчёт: " + session.Score : "Монстр вас поймал";
            nextButton.gameObject.SetActive(won && Application.CanStreamedLevelBeLoaded("Level" + (levelNumber + 1)));
        }
    }
}
