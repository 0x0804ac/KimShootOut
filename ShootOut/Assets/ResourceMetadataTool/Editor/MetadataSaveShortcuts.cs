using System.Linq;
using UnityEditor.ShortcutManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace ResourceMetadataTool.Editor
{
    internal enum MetadataSaveCommand { SAVE, SAVE_AS }

    internal static class MetadataSaveShortcuts
    {
        internal const string SAVE_ID = "Resource Metadata/Save";
        internal const string SAVE_AS_ID = "Resource Metadata/Save As";

        private static IShortcutManager getManager()
        {
            return ShortcutManager.instance;
        }

        [Shortcut(SAVE_ID, typeof(ResourceMetadataWindow), KeyCode.S, ShortcutModifiers.Action)]
        private static void save(ShortcutArguments args)
        {
            ((ResourceMetadataWindow)args.context).RequestSave(MetadataSaveCommand.SAVE);
        }

        [Shortcut(SAVE_AS_ID, typeof(ResourceMetadataWindow), KeyCode.S, ShortcutModifiers.Action | ShortcutModifiers.Shift)]
        private static void saveAs(ShortcutArguments args)
        {
            ((ResourceMetadataWindow)args.context).RequestSave(MetadataSaveCommand.SAVE_AS);
        }

        private static string id(MetadataSaveCommand command)
        {
            return command == MetadataSaveCommand.SAVE ? SAVE_ID : SAVE_AS_ID;
        }

        internal static string Caption(MetadataSaveCommand command)
        {
            var binding = getManager().GetShortcutBinding(id(command));
            return binding.keyCombinationSequence.Any() ? binding.ToString() : ResourceEditorText.Get("Unassigned");
        }

        internal static bool TryRebind(MetadataSaveCommand command, KeyCombination key)
        {
            var other = command == MetadataSaveCommand.SAVE ? MetadataSaveCommand.SAVE_AS : MetadataSaveCommand.SAVE;
            if (startsWith(id(other), key)) return false;
            var binding = new ShortcutBinding(key);
            if (binding.Equals(getManager().GetShortcutBinding(id(command)))) return true;
            ensureWritableProfile();
            getManager().RebindShortcut(id(command), binding);
            return true;
        }

        private static void ensureWritableProfile()
        {
            if (!getManager().IsProfileReadOnly(getManager().activeProfileId)) return;
            var existing = getManager().GetAvailableProfileIds().ToArray();
            string profile = ResourceCatalogEntries.UniqueName("Resource Metadata", existing.Contains);
            getManager().CreateProfile(profile);
            getManager().activeProfileId = profile;
        }

        internal static void RestoreDefaults()
        {
            if (getManager().IsShortcutOverridden(SAVE_ID)) getManager().ClearShortcutOverride(SAVE_ID);
            if (getManager().IsShortcutOverridden(SAVE_AS_ID)) getManager().ClearShortcutOverride(SAVE_AS_ID);
        }

        internal static bool Uses(KeyDownEvent input)
        {
            return TryRead(input, out var key) &&
                (startsWith(SAVE_ID, key) || startsWith(SAVE_AS_ID, key));
        }

        private static bool startsWith(string commandId, KeyCombination key)
        {
            return getManager().GetShortcutBinding(commandId).keyCombinationSequence.FirstOrDefault().Equals(key);
        }

        internal static bool TryRead(KeyDownEvent input, out KeyCombination key)
        {
            key = default;
            switch (input.keyCode)
            {
                case KeyCode.None:
                case KeyCode.LeftShift: case KeyCode.RightShift:
                case KeyCode.LeftAlt: case KeyCode.RightAlt: case KeyCode.AltGr:
                case KeyCode.LeftControl: case KeyCode.RightControl:
                case KeyCode.LeftCommand: case KeyCode.RightCommand:
                case KeyCode.LeftWindows: case KeyCode.RightWindows:
                    return false;
            }
            var modifiers = ShortcutModifiers.None;
            if (input.actionKey) modifiers |= ShortcutModifiers.Action;
            if (input.altKey) modifiers |= ShortcutModifiers.Alt;
            if (input.shiftKey) modifiers |= ShortcutModifiers.Shift;
            if (Application.platform == RuntimePlatform.OSXEditor && input.ctrlKey) modifiers |= ShortcutModifiers.Control;
            key = new KeyCombination(input.keyCode, modifiers);
            return true;
        }
    }
}
