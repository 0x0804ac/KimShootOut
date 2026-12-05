using System;
using UnityEditor;
using UnityEditor.ShortcutManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace ResourceMetadataTool.Editor
{
    internal sealed class ResourceMetadataOptions : EditorWindow
    {
        private sealed class ShortcutRow : VisualElement
        {
            internal readonly MetadataSaveCommand command;
            private readonly Button binding;

            internal ShortcutRow(MetadataSaveCommand command, string caption, string buttonName, Action<ShortcutRow> record)
            {
                this.command = command;
                style.flexDirection = FlexDirection.Row;
                style.alignItems = Align.Center;
                style.marginBottom = 4;
                var label = new Label(ResourceEditorText.Get(caption));
                label.style.flexGrow = 1;
                binding = new Button { name = buttonName, tooltip = ResourceEditorText.Get("Change shortcut") };
                binding.BindClick(record, this);
                binding.style.width = 154;
                Add(label);
                Add(binding);
            }

            internal void Refresh(bool recording)
            {
                binding.text = recording ?
                    ResourceEditorText.Get("Press shortcut…") : MetadataSaveShortcuts.Caption(command);
            }
        }

        private ShortcutRow save;
        private ShortcutRow saveAs;
        private ShortcutRow recording;
        private Label message;
        private SystemLanguage displayedLanguage;

        internal static void Open(EditorWindow owner)
        {
            if (HasOpenInstances<ResourceMetadataOptions>()) { GetWindow<ResourceMetadataOptions>().Focus(); return; }
            var window = CreateInstance<ResourceMetadataOptions>();
            var size = window.minSize;
            window.position = new Rect(owner.position.xMax - size.x, owner.position.y + 24, size.x, size.y);
            window.ShowUtility();
        }

        private void OnEnable()
        {
            minSize = new Vector2(365, 166);
            ShortcutManager.instance.shortcutBindingChanged += bindingChanged;
            ShortcutManager.instance.activeProfileChanged += profileChanged;
        }

        private void OnDisable()
        {
            ShortcutManager.instance.shortcutBindingChanged -= bindingChanged;
            ShortcutManager.instance.activeProfileChanged -= profileChanged;
            rootVisualElement.UnregisterCallback<KeyDownEvent>(recordKey, TrickleDown.TrickleDown);
        }

        private void OnInspectorUpdate()
        {
            if (displayedLanguage != ResourceEditorLanguage.GetCurrent()) CreateGUI();
        }

        public void CreateGUI()
        {
            prepareView();
            addBindings();
            addActions();
            refreshBindings();
        }

        private void prepareView()
        {
            displayedLanguage = ResourceEditorLanguage.GetCurrent();
            titleContent = new GUIContent(ResourceEditorText.Get("Resource Metadata Options"));
            var root = rootVisualElement;
            root.Clear();
            root.style.paddingLeft = root.style.paddingRight = 12;
            root.style.paddingTop = root.style.paddingBottom = 10;
            root.UnregisterCallback<KeyDownEvent>(recordKey, TrickleDown.TrickleDown);
            root.RegisterCallback<KeyDownEvent>(recordKey, TrickleDown.TrickleDown);
            recording = null;
        }

        private void addBindings()
        {
            var heading = new Label(ResourceEditorText.Get("Keyboard shortcuts"));
            heading.style.unityFontStyleAndWeight = FontStyle.Bold;
            heading.style.marginBottom = 8;
            save = new ShortcutRow(MetadataSaveCommand.SAVE, "Save", "bind-save", beginRecording);
            saveAs = new ShortcutRow(MetadataSaveCommand.SAVE_AS, "Save As", "bind-save-as", beginRecording);
            rootVisualElement.Add(heading);
            rootVisualElement.Add(save);
            rootVisualElement.Add(saveAs);
        }

        private void addActions()
        {
            message = new Label { name = "shortcut-message" };
            message.style.whiteSpace = WhiteSpace.Normal;
            rootVisualElement.Add(message);
            var reset = new Button { name = "reset-shortcuts", text = ResourceEditorText.Get("Restore defaults") };
            reset.BindClick(restoreDefaults);
            reset.style.alignSelf = Align.FlexEnd;
            reset.style.marginTop = 6;
            rootVisualElement.Add(reset);
        }

        private void beginRecording(ShortcutRow row)
        {
            recording = row;
            message.text = ResourceEditorText.Get("Press a key combination. Esc cancels.");
            refreshBindings();
        }

        private void recordKey(KeyDownEvent key)
        {
            if (recording == null) return;
            key.StopImmediatePropagation();
            if (key.keyCode == KeyCode.Escape) { finishRecording(); return; }
            if (!MetadataSaveShortcuts.TryRead(key, out var combination)) return;
            if (MetadataSaveShortcuts.TryRebind(recording.command, combination)) finishRecording();
            else message.text = ResourceEditorText.Get("Save and Save As need different shortcuts.");
        }

        private void finishRecording()
        {
            recording = null;
            message.text = "";
            refreshBindings();
        }

        private void OnLostFocus()
        {
            if (recording != null) finishRecording();
        }

        private void restoreDefaults()
        {
            MetadataSaveShortcuts.RestoreDefaults();
            finishRecording();
        }

        private void bindingChanged(ShortcutBindingChangedEventArgs _)
        {
            refreshBindings();
        }

        private void profileChanged(ActiveProfileChangedEventArgs _)
        {
            refreshBindings();
        }

        private void refreshBindings()
        {
            save?.Refresh(recording == save);
            saveAs?.Refresh(recording == saveAs);
        }
    }
}
