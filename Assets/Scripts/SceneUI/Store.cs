using UnityEngine;

namespace KomnataPamyati
{
    // Общий доступ к сохранениям из всех сцен
    public static class Store
    {
        static SaveSystem save;
        public static SaveSystem Save { get { return save ?? (save = new SaveSystem(Application.persistentDataPath)); } }
    }
}
