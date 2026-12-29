using UnityEngine;
using UnityEngine.SceneManagement;

namespace KomnataPamyati
{
    public class MainMenu : MonoBehaviour
    {
        public void Play() { SceneManager.LoadScene("LevelSelect"); }
        public void Back() { SceneManager.LoadScene("MainMenu"); }
        public void Quit() { Application.Quit(); }
    }
}
