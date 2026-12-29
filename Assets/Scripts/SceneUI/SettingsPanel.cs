using UnityEngine;
using UnityEngine.UI;

namespace KomnataPamyati
{
    public class SettingsPanel : MonoBehaviour
    {
        public Slider music, sounds;
        public Toggle fullscreen;

        void OnEnable()
        {
            var s = Store.Save.LoadSettings();
            music.value = s.music;
            sounds.value = s.sounds;
            fullscreen.isOn = s.fullscreen;
        }

        void Update() { MusicPlayer.Volume = music.value; } // громкость слышно сразу

        void OnDisable()
        {
            Store.Save.SaveSettings(new Settings { music = music.value, sounds = sounds.value, fullscreen = fullscreen.isOn });
            Screen.fullScreen = fullscreen.isOn;
        }
    }
}
