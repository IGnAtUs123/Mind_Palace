using UnityEngine;
using UnityEngine.SceneManagement;

namespace KomnataPamyati
{
    // Создаётся сам и живёт во всех сценах. Треки лежат в Resources/Music.
    public class MusicPlayer : MonoBehaviour
    {
        public static bool Chase;
        public static float Volume = 0.7f;
        AudioSource source;
        AudioClip menu, game, chase;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var go = new GameObject("Music");
            DontDestroyOnLoad(go);
            go.AddComponent<MusicPlayer>();
        }

        void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.loop = true;
            menu = Resources.Load<AudioClip>("Music/menu");
            game = Resources.Load<AudioClip>("Music/game");
            chase = Resources.Load<AudioClip>("Music/chase");
            Volume = Store.Save.LoadSettings().music;
        }

        void Update()
        {
            bool level = SceneManager.GetActiveScene().name.StartsWith("Level") && SceneManager.GetActiveScene().name != "LevelSelect";
            var clip = !level ? menu : Chase ? chase : game;
            source.volume = Volume;
            if (source.clip == clip) return;
            source.clip = clip;
            source.Play();
        }
    }
}
