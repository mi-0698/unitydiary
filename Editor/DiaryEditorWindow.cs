using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using UnityDiary.Editor.Data;
using UnityDiary.Editor.Logic;

namespace UnityDiary.Editor
{
    public class DiaryEditorWindow : EditorWindow
    {
        [MenuItem("Tools/Mitsuki/Unity Diary")]
        public static void ShowWindow()
        {
            DiaryEditorWindow wnd = GetWindow<DiaryEditorWindow>();
            wnd.titleContent = new GUIContent("Unity Diary");
            wnd.minSize = new Vector2(500, 300);
        }

        // State
        private DateTime _currentMonth;
        private DateTime _selectedDate;
        private DiaryDataWrapper _dataWrapper;
        private Dictionary<string, DiaryEntry> _entryLookup; // Key: yyyy-MM-dd
        
        // UI Elements
        private Label _yearMonthLabel;
        private VisualElement _daysGrid;
        
        private Label _selectedDateLabel;
        private TextField _titleField;
        private TextField _contentField;

        // Settings Elements
        private VisualElement _settingsOverlay;
        private SliderInt _fontSizeSlider;
        private ColorField _themeColorField;
        private DiaryAppSettings _appSettings;

        // ... in OnEnable
        private void OnEnable()
        {
            _currentMonth = DateTime.Now;
            _selectedDate = DateTime.Now;
            LoadData();
            _appSettings = DiaryStorage.LoadSettings(); // Load Settings
        }
        
        // ... in CreateGUI
        private void CreateGUI()
        {
            // Load UXML
            var visualTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UnityDiary/Editor/Resources/DiaryWindow.uxml");
            if (visualTree == null)
            {
                // Fallback if file not found (e.g. during first create)
                Label errorLabel = new Label("UXML not found. Please check path: Assets/UnityDiary/Editor/Resources/DiaryWindow.uxml");
                rootVisualElement.Add(errorLabel);
                return;
            }
            visualTree.CloneTree(rootVisualElement);
            Debug.Log($"[UnityDiary] Loaded UXML. Root children count: {rootVisualElement.childCount}");

            // Load USS
            var styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UnityDiary/Editor/Resources/DiaryWindow.uss");
            if (styleSheet != null)
            {
                rootVisualElement.styleSheets.Add(styleSheet);
            }
            else Debug.LogWarning("[UnityDiary] USS not found.");

            // Bind Elements
            try {
                BindToolbar();
                BindCalendar();
                BindEditor();
                BindSettings(); // New binding
            } catch (System.Exception e) {
                Debug.LogError($"[UnityDiary] Error during binding: {e}");
            }

            RefreshCalendar();
            RefreshEditor();
            ApplySettings(); // Apply initial settings
        }

        // ...

        private void BindSettings()
        {
            _settingsOverlay = rootVisualElement.Q<VisualElement>("SettingsOverlay");
            
            // Open Button
            var settingsBtn = rootVisualElement.Q<Button>("SettingsBtn");
            if (settingsBtn != null) settingsBtn.clicked += () => {
                 _settingsOverlay.style.display = DisplayStyle.Flex;
                 // Initialize values
                 _fontSizeSlider.value = _appSettings.fontSize;
                 _themeColorField.value = _appSettings.themeColor;
            };
            
            // Close Button
            var closeBtn = rootVisualElement.Q<Button>("CloseSettingsBtn");
            if (closeBtn != null) closeBtn.clicked += () => {
                _settingsOverlay.style.display = DisplayStyle.None;
                DiaryStorage.SaveSettings(_appSettings);
            };

            // Inputs
            _fontSizeSlider = rootVisualElement.Q<SliderInt>("FontSizeSlider");
            if (_fontSizeSlider != null)
            {
                _fontSizeSlider.RegisterValueChangedCallback(evt => {
                    _appSettings.fontSize = evt.newValue;
                    ApplySettings();
                });
            }

            _themeColorField = rootVisualElement.Q<ColorField>("ThemeColorField");
            if (_themeColorField != null)
            {
                _themeColorField.RegisterValueChangedCallback(evt => {
                    _appSettings.themeColor = evt.newValue;
                    ApplySettings();
                });
            }
        }

        private void ApplySettings()
        {
            if (_contentField == null) return;

            // Apply Font Size
            _contentField.style.fontSize = _appSettings.fontSize;
            _titleField.style.fontSize = _appSettings.fontSize + 4; // Slightly larger title

            // Apply Theme Color (Example: Toolbar underline or selection color)
            // Just tinting the toolbar border for now as a demo
            var toolbar = rootVisualElement.Q<VisualElement>("Toolbar");
            if (toolbar != null)
            {
                toolbar.style.borderBottomColor = _appSettings.themeColor;
            }
            
            // Re-render calendar to apply selection color if needed
            // (For now, just CSS handles it, but we could inject color here)
        }
        
        // ... (existing methods: SaveEntry, etc) ...

        private void LoadData()
        {
            _dataWrapper = DiaryStorage.LoadData();
            _entryLookup = new Dictionary<string, DiaryEntry>();
            if (_dataWrapper != null)
            {
                foreach (var entry in _dataWrapper.entries)
                {
                    if (!_entryLookup.ContainsKey(entry.date))
                    {
                        _entryLookup.Add(entry.date, entry);
                    }
                }
            }
        }

        private void SaveEntry()
        {
            string dateKey = _selectedDate.ToString("yyyy-MM-dd");
            DiaryEntry entry;
            
            // Check if entry exists
            if (_entryLookup.TryGetValue(dateKey, out entry))
            {
                // Update existing
                entry.title = _titleField.value;
                entry.content = _contentField.value;
            }
            else
            {
                // Create new
                entry = new DiaryEntry
                {
                    date = dateKey,
                    title = _titleField.value,
                    content = _contentField.value
                };
                _entryLookup.Add(dateKey, entry);
                _dataWrapper.entries.Add(entry);
                
                // Refresh calendar to show indicator
                RefreshCalendar();
            }

            DiaryStorage.SaveData(_dataWrapper);
        }

        // --- Binding & Logic ---

        private void BindToolbar()
        {
            _yearMonthLabel = rootVisualElement.Q<Label>("YearMonthLabel");
            
            var prevBtn = rootVisualElement.Q<Button>("PrevMonthBtn");
            if (prevBtn != null) prevBtn.clicked += () => ChangeMonth(-1);
            else Debug.LogError("[UnityDiary] PrevMonthBtn not found in UXML.");

            var nextBtn = rootVisualElement.Q<Button>("NextMonthBtn");
            if (nextBtn != null) nextBtn.clicked += () => ChangeMonth(1);
            else Debug.LogError("[UnityDiary] NextMonthBtn not found in UXML.");

            var todayBtn = rootVisualElement.Q<Button>("JumpTodayBtn");
            if (todayBtn != null)
            {
                todayBtn.clicked += () => {
                    _currentMonth = DateTime.Now;
                    _selectedDate = DateTime.Now;
                    RefreshCalendar();
                    RefreshEditor();
                };
            }
            else Debug.LogError("[UnityDiary] JumpTodayBtn not found in UXML.");
        }

        private void BindCalendar()
        {
            _daysGrid = rootVisualElement.Q<VisualElement>("DaysGrid");
        }

        private void BindEditor()
        {
            _selectedDateLabel = rootVisualElement.Q<Label>("SelectedDateLabel");
            _titleField = rootVisualElement.Q<TextField>("TitleField");
            _contentField = rootVisualElement.Q<TextField>("ContentField");

            // Auto-save on change
            if (_titleField != null) _titleField.RegisterValueChangedCallback(evt => SaveEntry());
            else Debug.LogError("[UnityDiary] TitleField not found.");
            
            if (_contentField != null) _contentField.RegisterValueChangedCallback(evt => SaveEntry());
            else Debug.LogError("[UnityDiary] ContentField not found.");
        }

        private void ChangeMonth(int add)
        {
            _currentMonth = _currentMonth.AddMonths(add);
            RefreshCalendar();
        }

        private void RefreshCalendar()
        {
            if (_daysGrid == null) return;
            _daysGrid.Clear();
            _yearMonthLabel.text = _currentMonth.ToString("yyyy / MM");

            // Calendar Logic
            // 1. Get first day of month
            DateTime firstDayOfMonth = new DateTime(_currentMonth.Year, _currentMonth.Month, 1);
            int daysInMonth = DateTime.DaysInMonth(_currentMonth.Year, _currentMonth.Month);
            
            // 2. Day of week (Sunday = 0)
            int startDayOfWeek = (int)firstDayOfMonth.DayOfWeek; // 0=Sun, 1=Mon...

            // 3. Draw empty slots for previous month
            for (int i = 0; i < startDayOfWeek; i++)
            {
                Button emptyBtn = new Button();
                emptyBtn.AddToClassList("calendar-day-btn");
                emptyBtn.AddToClassList("empty-day"); // Make invisible
                _daysGrid.Add(emptyBtn);
            }

            // 4. Draw days
            for (int day = 1; day <= daysInMonth; day++)
            {
                DateTime date = new DateTime(_currentMonth.Year, _currentMonth.Month, day);
                string dateStr = date.ToString("yyyy-MM-dd");

                Button dayBtn = new Button { text = day.ToString() };
                dayBtn.AddToClassList("calendar-day-btn");

                // Highlight Today
                if (date.Date == DateTime.Now.Date)
                {
                    dayBtn.AddToClassList("today");
                }

                // Highlight Selected
                if (date.Date == _selectedDate.Date)
                {
                    dayBtn.AddToClassList("selected");
                }

                // Highlight if has entry
                if (_entryLookup.ContainsKey(dateStr))
                {
                    dayBtn.AddToClassList("has-entry");
                }

                // Click Event
                dayBtn.clicked += () => {
                    _selectedDate = date;
                    RefreshCalendar(); // Redraw to update selection highlight
                    RefreshEditor();
                };

                _daysGrid.Add(dayBtn);
            }
        }

        private void RefreshEditor()
        {
            if (_selectedDateLabel == null) return;

            string dateKey = _selectedDate.ToString("yyyy-MM-dd");
            string displayDate = _selectedDate.ToString("yyyy / MM / dd (ddd)");
            _selectedDateLabel.text = displayDate;

            if (_entryLookup.TryGetValue(dateKey, out DiaryEntry entry))
            {
                _titleField.SetValueWithoutNotify(entry.title);
                _contentField.SetValueWithoutNotify(entry.content);
            }
            else
            {
                _titleField.SetValueWithoutNotify("");
                _contentField.SetValueWithoutNotify("");
            }
        }
    }
}
