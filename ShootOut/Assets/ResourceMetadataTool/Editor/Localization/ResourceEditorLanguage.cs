using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace ResourceMetadataTool.Editor
{
    internal static class ResourceEditorLanguage
    {
        // Unity 6 exposes its effective UI language on an internal type. Bind the getters once.
        private static readonly Type database = typeof(EditorWindow).Assembly.GetType("UnityEditor.LocalizationDatabase");
        private static readonly Func<bool> readEnabled = bindGetter<bool>("enableEditorLocalization");
        private static readonly Func<SystemLanguage> readActiveLanguage = bindGetter<SystemLanguage>("currentEditorLanguage");

        internal static SystemLanguage GetCurrent()
        {
            bool enabled = readEnabled?.Invoke() ?? EditorPrefs.GetBool("Editor.kEnableEditorLocalization", true);
            if (!enabled)
                return SystemLanguage.English;
            if (readActiveLanguage != null)
                return readActiveLanguage();

            string preference = EditorPrefs.GetString("Editor.kEditorLocale", "");
            return Enum.TryParse(preference, true, out SystemLanguage language) ? language : SystemLanguage.English;
        }

        private static Func<T> bindGetter<T>(string property)
        {
            const BindingFlags FLAGS = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
            var getter = database?.GetProperty(property, FLAGS)?.GetGetMethod(true);
            return getter == null ? null : Delegate.CreateDelegate(typeof(Func<T>), getter, false) as Func<T>;
        }
    }
}
