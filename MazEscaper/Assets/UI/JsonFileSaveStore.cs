using System.IO;
using Core;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: zapis gry jako JSON w pliku (GDD 10.4), w katalogu danych gracza (Application.persistentDataPath).
    /// Zapis przez plik tymczasowy, żeby przerwany zapis nie zniszczył poprzedniego.
    /// </summary>
    public class JsonFileSaveStore : ISaveStore
    {
        private readonly string path;

        public JsonFileSaveStore(string fileName = "save.json")
        {
            path = Path.Combine(Application.persistentDataPath, fileName);
        }

        public bool HasSave
        {
            get { return File.Exists(path); }
        }

        public void Save(SaveData data)
        {
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(data));
            if (File.Exists(path))
                File.Delete(path);
            File.Move(temp, path);
        }

        public SaveData Load()
        {
            return JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
        }

        public void Delete()
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }
}
