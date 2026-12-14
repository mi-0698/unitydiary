using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityDiary.Editor.Data
{
    [Serializable]
    public class DiaryEntry
    {
        public string id;
        public string date; // Format: yyyy-MM-dd
        public string title;
        public string content;
        public long createdAt;

        public DiaryEntry()
        {
            id = Guid.NewGuid().ToString();
            createdAt = DateTime.Now.Ticks;
        }
    }

    [Serializable]
    public class DiaryDataWrapper
    {
        public List<DiaryEntry> entries = new List<DiaryEntry>();
    }

    [Serializable]
    public class DiaryAppSettings
    {
        public int fontSize = 14;
        public Color themeColor = new Color(0.3f, 0.6f, 0.9f); // Default Blue-ish
    }
}
