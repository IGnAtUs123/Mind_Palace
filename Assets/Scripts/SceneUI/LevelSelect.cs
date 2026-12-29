using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace KomnataPamyati
{
    public class LevelSelect : MonoBehaviour
    {
        public Button[] levelButtons; // по порядку: 1, 2, 3…

        void Start()
        {
            var progress = Store.Save.LoadProgress();
            for (int i = 0; i < levelButtons.Length; i++)
            {
                int number = i + 1;
                bool open = Rules.IsUnlocked(progress, number);
                var best = progress.bestScores.Find(b => b.level == number);
                levelButtons[i].interactable = open;
                levelButtons[i].GetComponentInChildren<Text>().text = number + "\n" +
                    (!open ? "закрыт" : best != null ? best.score + " очков" : "доступен");
                levelButtons[i].onClick.AddListener(() => SceneManager.LoadScene("Level" + number));
            }
        }
    }
}
