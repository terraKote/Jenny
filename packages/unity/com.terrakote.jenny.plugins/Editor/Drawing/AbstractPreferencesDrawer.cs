using System;
using System.IO;
using System.Linq;
using DesperateDevs.Serialization;
using UnityEditor;
using UnityEditor.Graphs;
using UnityEngine;

namespace DesperateDevs.Unity.Editor
{
    public interface IPreferencesDrawer
    {
        string Title { get; }

        void Initialize(Preferences preferences);
        void DrawHeader(Preferences preferences);
        void DrawContent(Preferences preferences);
    }

    public static class Styles
    {
        static GUIStyle _sectionHeader;

        public static GUIStyle SectionHeader => _sectionHeader ??= new GUIStyle("OL Title");

        static GUIStyle _sectionContent;

        public static GUIStyle SectionContent =>
            _sectionContent ??= new GUIStyle("OL Box")
            {
                stretchHeight = false
            };

        static GUIStyle _errorLabel;

        public static GUIStyle ErrorLabel =>
            _errorLabel ??= new GUIStyle(GUI.skin.label)
            {
                wordWrap = true,
                normal =
                {
                    textColor = Color.red
                }
            };

        static GUIStyle _toolbarSearchTextField;

        public static GUIStyle ToolbarSearchTextField =>
            _toolbarSearchTextField ??= GUI.skin.FindStyle("ToolbarSearchTextField");

        static GUIStyle _toolbarSearchCancelButtonStyle;

        public static GUIStyle ToolbarSearchCancelButtonStyle =>
            _toolbarSearchCancelButtonStyle ??= GUI.skin.FindStyle("ToolbarSearchCancelButton");
    }

    public static class EditorLayout
    {
        public static bool DrawSectionHeaderToggle(string header, bool value) =>
            GUILayout.Toggle(value, header, Styles.SectionHeader);

        public static void BeginSectionContent() =>
            EditorGUILayout.BeginVertical(Styles.SectionContent);

        public static void EndSectionContent() =>
            EditorGUILayout.EndVertical();

        public static Rect BeginVerticalBox() =>
            EditorGUILayout.BeginVertical(GUI.skin.box);

        public static void EndVerticalBox() =>
            EditorGUILayout.EndVertical();

        public static Texture2D LoadTexture(string label)
        {
            var guid = AssetDatabase.FindAssets(label).FirstOrDefault();
            return guid != null
                ? AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guid))
                : null;
        }

        public static Rect DrawTexture(Texture2D texture)
        {
            if (texture != null)
            {
                var ratio = (float)texture.width / texture.height;
                var rect = GUILayoutUtility.GetAspectRect(ratio, GUILayout.ExpandWidth(true));
                GUI.DrawTexture(rect, texture, ScaleMode.ScaleAndCrop);
                return rect;
            }
            else
            {
                return new Rect();
            }
        }

        public static bool ObjectFieldButton(string label, string buttonText)
        {
            bool clicked;
            EditorGUILayout.BeginHorizontal();
            {
                EditorGUILayout.LabelField(label, GUILayout.Width(146));
                clicked = GUILayout.Button(buttonText, EditorStyles.objectField);
            }
            EditorGUILayout.EndHorizontal();

            return clicked;
        }

        public static string ObjectFieldOpenFolderPanel(string label, string buttonText, string defaultPath)
        {
            if (ObjectFieldButton(label, buttonText))
            {
                var path = defaultPath ?? "Assets/";
                if (!Directory.Exists(path))
                    path = "Assets/";

                path = EditorUtility.OpenFolderPanel(label, path, string.Empty);
                return path.Replace($"{Directory.GetCurrentDirectory()}/", string.Empty);
            }
            else
            {
                return null;
            }
        }

        public static string ObjectFieldOpenFilePanel(string label, string buttonText, string defaultPath,
            string extension)
        {
            if (ObjectFieldButton(label, buttonText))
            {
                var path = defaultPath ?? "Assets/";
                if (!File.Exists(path))
                    path = "Assets/";

                path = EditorUtility.OpenFilePanel(label, path, extension);
                return path.Replace($"{Directory.GetCurrentDirectory()}/", string.Empty);
            }
            else
            {
                return null;
            }
        }

        public static bool MiniButton(string c) => MiniButton(c, EditorStyles.miniButton);
        public static bool MiniButtonLeft(string c) => MiniButton(c, EditorStyles.miniButtonLeft);
        public static bool MiniButtonMid(string c) => MiniButton(c, EditorStyles.miniButtonMid);
        public static bool MiniButtonRight(string c) => MiniButton(c, EditorStyles.miniButtonRight);

        static bool MiniButton(string c, GUIStyle style)
        {
            var options = c.Length == 1
                ? new[] { GUILayout.Width(19) }
                : Array.Empty<GUILayoutOption>();

            var clicked = GUILayout.Button(c, style, options);
            if (clicked)
                GUI.FocusControl(null);

            return clicked;
        }

        const int DefaultFoldoutMargin = 11;

        public static bool Foldout(bool foldout, string content, int leftMargin = DefaultFoldoutMargin) =>
            Foldout(foldout, content, EditorStyles.foldout, leftMargin);

        public static bool Foldout(bool foldout, string content, GUIStyle style, int leftMargin = DefaultFoldoutMargin)
        {
            EditorGUILayout.BeginHorizontal();
            {
                GUILayout.Space(leftMargin);
                foldout = EditorGUILayout.Foldout(foldout, content, style);
            }
            EditorGUILayout.EndHorizontal();
            return foldout;
        }

        public static string SearchTextField(string searchString)
        {
            var guiChanged = GUI.changed;
            GUILayout.BeginHorizontal();
            {
                searchString = GUILayout.TextField(searchString, Styles.ToolbarSearchTextField);
                if (GUILayout.Button(string.Empty, Styles.ToolbarSearchCancelButtonStyle))
                    searchString = string.Empty;
            }
            GUILayout.EndHorizontal();
            GUI.changed = guiChanged;

            return searchString;
        }

        public static bool MatchesSearchString(string str, string search)
        {
            var searches = search.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return searches.Length == 0 || searches.Any(str.Contains);
        }
    }

    public abstract class AbstractPreferencesDrawer : IPreferencesDrawer
    {
        public abstract string Title { get; }

        protected bool _drawContent = true;

        public abstract void Initialize(Preferences preferences);
        public abstract void DrawHeader(Preferences preferences);

        public virtual void DrawContent(Preferences preferences)
        {
            var title = _drawContent ? $"▼ {Title}" : $"▶ {Title}";
            _drawContent = EditorLayout.DrawSectionHeaderToggle(title, _drawContent);
            if (_drawContent)
            {
                EditorLayout.BeginSectionContent();
                {
                    OnDrawContent(preferences);
                }
                EditorLayout.EndSectionContent();
            }
        }

        protected abstract void OnDrawContent(Preferences preferences);
    }

     public class PreferencesWindow : EditorWindow
    {
        public Preferences Preferences => _preferences;

        string _propertiesPath;
        string _userPropertiesPath;
        string[] _preferencesDrawerNames;
        bool _minified;
        bool _doubleQuotedValues;

        Preferences _preferences;
        IPreferencesDrawer[] _preferencesDrawers;
        Vector2 _scrollViewPosition;

        Exception _configException;

        public void Initialize(
            string propertiesPath,
            string userPropertiesPath,
            bool minified,
            bool doubleQuotedValues,
            params string[] preferencesDrawerNames)
        {
            _propertiesPath = propertiesPath;
            _userPropertiesPath = userPropertiesPath;
            _preferencesDrawerNames = preferencesDrawerNames;
            _minified = minified;
            _doubleQuotedValues = doubleQuotedValues;
        }

        void Initialize()
        {
            try
            {
                _preferences = new Preferences(_propertiesPath, _userPropertiesPath, _doubleQuotedValues)
                {
                    Minified = _minified
                };
                var availableDrawers = TypeCache.GetTypesDerivedFrom<IPreferencesDrawer>();
                _preferencesDrawers = _preferencesDrawerNames
                    .Select(drawerName => availableDrawers.SingleOrDefault(type => type.FullName == drawerName))
                    .Where(type => type != null)
                    .Select(type => (IPreferencesDrawer)Activator.CreateInstance(type))
                    .ToArray();

                foreach (var drawer in _preferencesDrawers)
                    drawer.Initialize(_preferences);

                _preferences.Save();
            }
            catch (Exception exception)
            {
                _preferencesDrawers = Array.Empty<IPreferencesDrawer>();
                _configException = exception;
            }
        }

        void OnGUI()
        {
            if (_preferencesDrawers == null)
                Initialize();

            DrawHeader();
            _scrollViewPosition = EditorGUILayout.BeginScrollView(_scrollViewPosition);
            {
                DrawContent();
            }
            EditorGUILayout.EndScrollView();

            if (GUI.changed)
                _preferences.Save();
        }

        void DrawHeader()
        {
            foreach (var drawer in _preferencesDrawers)
            {
                try
                {
                    drawer.DrawHeader(_preferences);
                }
                catch (Exception exception)
                {
                    DrawException(exception);
                }
            }
        }

        void DrawContent()
        {
            if (_configException == null)
            {
                for (var i = 0; i < _preferencesDrawers.Length; i++)
                {
                    try
                    {
                        _preferencesDrawers[i].DrawContent(_preferences);
                    }
                    catch (Exception exception)
                    {
                        DrawException(exception);
                    }

                    if (i < _preferencesDrawers.Length - 1)
                    {
                        EditorGUILayout.Space();
                    }
                }
            }
            else
            {
                DrawException(_configException);
            }
        }

        static void DrawException(Exception exception)
        {
            EditorGUILayout.LabelField(Event.current.alt ? exception.ToString() : exception.Message, Styles.ErrorLabel);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Please make sure the properties files are set up correctly.");
        }
    }
}
