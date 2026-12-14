using System.IO;
using UnityEditor;
using UnityEngine;
using UnityDiary.Editor.Data;

namespace UnityDiary.Editor.Logic
{
    public static class DiaryStorage
    {
        // Path in Assets folder (Unity style)
        private const string RELATIVE_DATA_PATH = "Assets/UnityDiary/Data/diary_data.json";
        private const string RELATIVE_SETTINGS_PATH = "Assets/UnityDiary/Data/diary_settings.json";
        public static DiaryDataWrapper LoadData()
        {
            return LoadJson<DiaryDataWrapper>(RELATIVE_DATA_PATH);
        }

        public static void SaveData(DiaryDataWrapper data)
        {
            SaveJson(RELATIVE_DATA_PATH, data);
        }

        public static DiaryAppSettings LoadSettings()
        {
             return LoadJson<DiaryAppSettings>(RELATIVE_SETTINGS_PATH);
        }

        public static void SaveSettings(DiaryAppSettings settings)
        {
            SaveJson(RELATIVE_SETTINGS_PATH, settings);
        }

        // Helper to reduce duplication
        private static T LoadJson<T>(string path) where T : new()
        {
            if (!File.Exists(path)) return new T();
            try {
                string json = File.ReadAllText(path);
                return JsonUtility.FromJson<T>(json) ?? new T();
            } catch (System.Exception e) {
                Debug.LogError($"[UnityDiary] Failed to load {path}: {e.Message}");
                return new T();
            }
        }

        private static void SaveJson<T>(string path, T data)
        {
            EnsureDirectoryExists();
            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(path, json);
        }

        private static void EnsureDirectoryExists()
        {
            string folderPath = "Assets/UnityDiary/Data";
            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }
        }
    }
}
