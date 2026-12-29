using UnityEngine;
using UnityEngine.UI;

namespace KomnataPamyati
{
    // Пиксельная анимация ходьбы. Лист 4x4: строки вниз, влево, вправо, вверх; в строке 4 кадра.
    public class SpriteWalk : MonoBehaviour
    {
        const float FramesPerSecond = 8;
        Sprite[,] frames;
        Image image;
        RectTransform rect;
        Vector2 last;
        float time;
        int direction;

        public static void Attach(RectTransform target, string sheet, float size)
        {
            var texture = Resources.Load<Texture2D>("Characters/" + sheet);
            if (texture == null) return; // нет картинки: остаётся цветной квадрат
            texture.filterMode = FilterMode.Point;
            var walk = target.gameObject.AddComponent<SpriteWalk>();
            int w = texture.width / 4, h = texture.height / 4;
            walk.frames = new Sprite[4, 4];
            for (int row = 0; row < 4; row++)
                for (int i = 0; i < 4; i++)
                    walk.frames[row, i] = UnityEngine.Sprite.Create(texture,
                        new Rect(i * w, texture.height - (row + 1) * h, w, h), new Vector2(0.5f, 0.5f));
            walk.rect = target;
            walk.image = target.GetComponent<Image>();
            walk.image.color = Color.white;
            walk.image.sprite = walk.frames[0, 0];
            target.sizeDelta = new Vector2(size, size);
        }

        void LateUpdate()
        {
            var delta = rect.anchoredPosition - last;
            last = rect.anchoredPosition;
            bool moving = delta.magnitude > 0.05f && delta.magnitude < 45; // большой скачок — это перестановка
            if (moving)
            {
                if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y)) direction = delta.x < 0 ? 1 : 2;
                else direction = delta.y < 0 ? 0 : 3;
                time += Time.deltaTime;
            }
            else time = 0;
            image.sprite = frames[direction, (int)(time * FramesPerSecond) % 4];
        }
    }
}
