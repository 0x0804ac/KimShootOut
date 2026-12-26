using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using static UnityEditor.L10n;

[assembly: UnityEditor.Localization]

namespace ShootOut.Editor.ResourceMetadataTool
{
    public sealed class ResourceMetadataWindow : EditorWindow
    {
        [SerializeField] private TextAsset file;
        [SerializeField] private ResourceCatalogFile document = new();
        private Vector2 scroll;

        [MenuItem("Tools/Resource Metadata Editor")]
        public static void Open()
        {
            GetWindow<ResourceMetadataWindow>().Show();
        }

        internal static void OpenAsset(TextAsset asset)
        {
            var window = GetWindow<ResourceMetadataWindow>();
            window.selectFile(asset);
            window.Focus();
        }

        private void OnEnable()
        {
            minSize = new Vector2(490, 250);
            titleContent = new GUIContent(Tr("Resource Metadata"));
            saveChangesMessage = Tr("Save changes to this metadata?");
        }

        private void selectFile(TextAsset asset)
        {
            if (asset == file && hasUnsavedChanges)
            {
                return;
            }

            try
            {
                if (asset != null && !ResourceMetadataImporter.IsMetadata(AssetDatabase.GetAssetPath(asset)))
                {
                    throw new InvalidDataException(Tr("Select a .resmeta or .resmetad file."));
                }
                var next = asset == null ? new ResourceCatalogFile() : ResourceCatalogFile.Read(asset);
                if (hasUnsavedChanges)
                {
                    int choice = EditorUtility.DisplayDialogComplex(titleContent.text, saveChangesMessage,
                        Tr("Save"), Tr("Cancel"), Tr("Discard changes"));
                    if (choice == 1 || (choice == 0 && !save(false)))
                    {
                        return;
                    }
                }

                file = asset;
                document = next;
                scroll = Vector2.zero;
                hasUnsavedChanges = false;
            }
            catch (Exception error)
            {
                EditorUtility.DisplayDialog(titleContent.text, error.Message, "OK");
            }
        }

        public override void SaveChanges()
        {
            save(false);
        }

        private bool save(bool saveAs)
        {
            string path = AssetDatabase.GetAssetPath(file);
            if (saveAs || string.IsNullOrEmpty(path))
            {
                path = EditorUtility.SaveFilePanelInProject(Tr("Save metadata"),
                    file == null ? "ResourceMetadata" : file.name, "resmeta", "");
                if (string.IsNullOrEmpty(path))
                {
                    return false;
                }
            }

            try
            {
                file = document.Save(path);
                document = ResourceCatalogFile.Read(file);
                base.SaveChanges();
                return true;
            }
            catch (Exception error)
            {
                EditorUtility.DisplayDialog(titleContent.text, error.Message, "OK");
                return false;
            }
        }

        private void OnGUI()
        {
            drawToolbar();
            if (file != null && AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(file)) == StandBakePlan.CatalogGuid)
            {
                EditorGUILayout.HelpBox(StandBaker.GetReport(), MessageType.Info);
            }
            EditorGUILayout.HelpBox(
                Tr("Use Addressables or assets in a Resources folder. Resources load in list order."), MessageType.Info);

            using var view = new EditorGUILayout.ScrollViewScope(scroll);
            scroll = view.scrollPosition;
            using var edits = new EditorGUI.ChangeCheckScope();
            var groups = document.GetGroups();
            foreach (var group in groups)
            {
                drawGroup(group);
            }
            if (GUILayout.Button(Tr("Add group")))
            {
                groups.Add(new ResourceCatalogFile.Group { name = $"Group {groups.Count + 1}" });
                listChanged();
            }
            if (edits.changed)
            {
                hasUnsavedChanges = true;
            }
        }

        private void drawToolbar()
        {
            Event input = Event.current;
            if (input.type == EventType.KeyDown && (input.control || input.command) && input.keyCode == KeyCode.S)
            {
                save(input.shift);
                input.Use();
            }

            using var bar = new EditorGUILayout.HorizontalScope(EditorStyles.toolbar);
            var selected = (TextAsset)EditorGUILayout.ObjectField(file, typeof(TextAsset), false);
            if (selected != file)
            {
                selectFile(selected);
            }
            if (GUILayout.Button(Tr("Save"), EditorStyles.toolbarButton))
            {
                SaveChanges();
            }
            if (GUILayout.Button(Tr("Save As"), EditorStyles.toolbarButton))
            {
                save(true);
            }
        }

        private void listChanged()
        {
            hasUnsavedChanges = true;
            GUI.FocusControl(null);
            GUIUtility.ExitGUI();
        }

        private void drawGroup(ResourceCatalogFile.Group group)
        {
            using var box = new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
            using (new EditorGUILayout.HorizontalScope())
            {
                group.name = EditorGUILayout.TextField(Tr("Group name"), group.name);
                string remove = Tr("Remove group");
                if (GUILayout.Button(remove, GUILayout.Width(110)))
                {
                    if (group.resources.Count == 0 || EditorUtility.DisplayDialog(remove, group.name, remove, Tr("Cancel")))
                    {
                        document.GetGroups().Remove(group);
                        listChanged();
                    }
                }
            }

            var items = group.resources;
            if (items.Count > 0)
            {
                using var header = new EditorGUILayout.HorizontalScope();
                GUILayout.Label(Tr("Resource key"), EditorStyles.miniLabel, GUILayout.Width(155));
                GUILayout.Label(Tr("Project asset"), EditorStyles.miniLabel);
            }
            for (int i = 0; i < items.Count; i++)
            {
                drawItem(group, i);
            }

            if (GUILayout.Button(Tr("Add to List")))
            {
                items.Add(new ResourceCatalogFile.Item());
                listChanged();
            }
        }

        private void drawItem(ResourceCatalogFile.Group group, int i)
        {
            var items = group.resources;
            using var row = new EditorGUILayout.HorizontalScope();
            items[i].key = EditorGUILayout.TextField(items[i].key, GUILayout.Width(155));
            var asset = EditorGUILayout.ObjectField(items[i].asset, typeof(Object), false);
            if (asset != items[i].asset && asset != null && string.IsNullOrWhiteSpace(items[i].key))
            {
                items[i].key = asset.name;
            }
            items[i].asset = asset;

            using (new EditorGUI.DisabledScope(i == 0))
            {
                if (GUILayout.Button("▲", GUILayout.Width(25)))
                {
                    (items[i - 1], items[i]) = (items[i], items[i - 1]);
                    listChanged();
                }
            }
            using (new EditorGUI.DisabledScope(i == items.Count - 1))
            {
                if (GUILayout.Button("▼", GUILayout.Width(25)))
                {
                    (items[i + 1], items[i]) = (items[i], items[i + 1]);
                    listChanged();
                }
            }
            if (GUILayout.Button("−", GUILayout.Width(25)))
            {
                items.RemoveAt(i);
                listChanged();
            }
        }
    }
}
