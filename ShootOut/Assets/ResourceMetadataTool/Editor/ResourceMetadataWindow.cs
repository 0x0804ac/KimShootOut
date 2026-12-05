using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace ResourceMetadataTool.Editor
{
    public sealed class ResourceMetadataWindow : EditorWindow
    {
        [SerializeField] private ResourceCatalog catalog;
        [UnityEngine.Serialization.FormerlySerializedAs("jsonPath"), SerializeField] private string filePath;
        [SerializeField] private string fileGuid;
        [SerializeField] private string lastSourceDirectory;
        [SerializeField] private MetadataSelection selection;
        [SerializeField] private MetadataNavigation history = new();
        [SerializeField] private ResourceMetadataWindow previousDocument;
        [SerializeField] private string sourcePath;
        [SerializeField] private string sourceScene;
        [SerializeField] private bool edited;
        [SerializeField] private bool syncOnSave = true;

        private GUIContent optionsIcon;
        private ResourceMetadataView view;
        private LegacyScenePicker legacyPicker;
        private SystemLanguage displayedLanguage;
        private ResourceCatalogEntries entries;
        private PlayModeMemoryScanner memoryScanner;
        private Func<string> chooseOpenPath = pickMetadataFile;
        private Func<MetadataSaveDialog, string> chooseSavePath = MetadataSaveDialog.Prompt;
        private Func<string, string, UnsavedChangesChoice> confirmChanges = MetadataSaveDialog.ConfirmChanges;

        internal ResourceCatalog GetCatalog()
        {
            return catalog;
        }

        internal Func<string> GetChooseOpenPath()
        {
            return chooseOpenPath;
        }

        internal void SetChooseOpenPath(Func<string> value)
        {
            chooseOpenPath = value;
        }

        internal Func<MetadataSaveDialog, string> GetChooseSavePath()
        {
            return chooseSavePath;
        }

        internal void SetChooseSavePath(Func<MetadataSaveDialog, string> value)
        {
            chooseSavePath = value;
        }

        internal Func<string, string, UnsavedChangesChoice> GetConfirmChanges()
        {
            return confirmChanges;
        }

        internal void SetConfirmChanges(Func<string, string, UnsavedChangesChoice> value)
        {
            confirmChanges = value;
        }

        private int getSelectedIndex()
        {
            return selection.GetIsAsset() ? catalog.resources.FindIndex(isSelectedAsset) : -1;
        }

        private bool isSelectedAsset(Resource row)
        {
            return row.resource.Equals(selection.asset);
        }

        private ResourceGroupNode getSelectedGroup()
        {
            return catalog.groups.nodes.Find(isSelectedGroup);
        }

        private bool isSelectedGroup(ResourceGroupNode group)
        {
            return group.name == selection.group;
        }

        private string getCurrentPath()
        {
            return ResourceFiles.ExistingPath(fileGuid) ?? filePath;
        }

        [MenuItem("Tools/Resource Metadata Editor")]
        public static void Open()
        {
            GetWindow<ResourceMetadataWindow>(ResourceEditorText.GetWindowTitle());
        }

        internal static void OpenAsset(string path)
        {
            run(openProjectDocument, path);
        }

        private static bool samePath(string left, string right)
        {
            return !string.IsNullOrEmpty(left) && !string.IsNullOrEmpty(right) &&
            string.Equals(Path.GetFullPath(left), Path.GetFullPath(right), ResourceFiles.GetPathComparison());
        }

        private static void openProjectDocument(string path)
        {
            var windows = Resources.FindObjectsOfTypeAll<ResourceMetadataWindow>();
            var existing = windows.FirstOrDefault(matchesPath);
            if (existing != null) { existing.focusFrom(null); return; }
            showDocument(MetadataDocument.Read(path), null, default);

            bool matchesPath(ResourceMetadataWindow window)
            {
                return samePath(window.getCurrentPath(), path);
            }
        }

        private static void showDocument(MetadataDocument document, ResourceMetadataWindow origin, MetadataSelection initial)
        {
            var windows = Resources.FindObjectsOfTypeAll<ResourceMetadataWindow>();
            var draft = windows.FirstOrDefault(matchesDraft);
            if (draft != null)
            {
                draft.focusFrom(origin);
                if (draft.view.GetTree().ContainsNode(initial)) draft.selectNode(initial);
                return;
            }
            var window = windows.FirstOrDefault(canReuseWindow) ??
                CreateInstance<ResourceMetadataWindow>();
            window.previousDocument = origin;
            window.history.ClearFiles();
            window.setDocument(document, initial);
            window.Show();
            window.CreateGUI();
            window.Focus();

            bool matchesDraft(ResourceMetadataWindow window)
            {
                return window.isCurrentDraft(document);
            }

            bool canReuseWindow(ResourceMetadataWindow w)
            {
                return w != origin && !w.edited && w.catalog?.GetIsSceneCatalog() == true && string.IsNullOrEmpty(w.getCurrentPath());
            }
        }

        private bool isCurrentDraft(MetadataDocument document)
        {
            return samePath(sourcePath, document.sourcePath) && sourceScene == document.catalog.scene;
        }

        private void setDocument(MetadataDocument document, MetadataSelection initial)
        {
            history.ClearSelections();
            selection = initial;
            sourcePath = document.sourcePath;
            sourceScene = sourcePath == null ? null : document.catalog.scene;
            bindDocument(document.catalog, document.filePath);
            setEdited(document.filePath == null);
        }

        private void focusFrom(ResourceMetadataWindow origin)
        {
            if (origin != null && origin != this) previousDocument = origin;
            if (view == null) CreateGUI();
            Focus();
        }

        private static MetadataSelection firstNode(ResourceCatalog data)
        {
            return data.GetIsSceneCatalog() ? default :
                MetadataSelection.Group(LegacySceneImport.Scenes(data).FirstOrDefault());
        }

        private void OnEnable()
        {
            restoreDocument();
            createServices();
            configureWindow();
        }

        private void restoreDocument()
        {
            if (catalog?.resources == null || !catalog.GetIsSceneCatalog() && catalog.resources.Count == 0 &&
                catalog.groups?.nodes?.Count == 0 && string.IsNullOrEmpty(filePath))
                catalog = ResourceMetadataImporter.NewCatalog();
        }

        private void createServices()
        {
            entries = new ResourceCatalogEntries(catalog);
            memoryScanner?.Dispose();
            memoryScanner = catalog.GetIsSceneCatalog() ? new PlayModeMemoryScanner(GetCatalog, onPlayMemoryMeasured) : null;
        }

        private void configureWindow()
        {
            hasUnsavedChanges = edited;
            minSize = new Vector2(650, 360);
            updateWindowText();
        }

        private void updateWindowText()
        {
            displayedLanguage = ResourceEditorLanguage.GetCurrent();
            string title = !string.IsNullOrEmpty(getCurrentPath()) ? Path.GetFileName(getCurrentPath()) : string.IsNullOrEmpty(sourcePath) ?
                ResourceEditorText.GetWindowTitle() : ResourceEditorText.Format("{0} (new metadata)", Path.GetFileName(sourcePath));
            titleContent = new GUIContent(title, titleContent.image);
            saveChangesMessage = ResourceEditorText.Get("Save changes to this scene metadata?");
            optionsIcon = new GUIContent(EditorGUIUtility.IconContent("_Popup").image, ResourceEditorText.Get("Resource Metadata Options"));
        }

        // Unity reserves this slot in the window title bar, beside the native window controls.
        private void showButton(Rect rect)
        {
            if (GUI.Button(rect, optionsIcon, EditorStyles.iconButton)) ResourceMetadataOptions.Open(this);
        }

        private void OnInspectorUpdate()
        {
            if (displayedLanguage != ResourceEditorLanguage.GetCurrent()) CreateGUI();
        }

        private void OnDisable()
        {
            unregisterShortcut();
            memoryScanner?.Dispose();
        }

        public void CreateGUI()
        {
            prepareView();
            createView();
            registerViewEvents();
            refreshView();
            memoryScanner?.Restart();
        }

        private void prepareView()
        {
            view?.CommitEdits();
            unregisterShortcut();
            updateWindowText();
            rootVisualElement.Clear();
        }

        private void unregisterShortcut()
        {
            rootVisualElement.UnregisterCallback<KeyDownEvent>(handleBackKey, TrickleDown.TrickleDown);
        }

        private void createView()
        {
            var toolbar = new ResourceMetadataToolbar(openAfterEdits,
                requestSave, requestSaveAs, catalog.GetIsSceneCatalog());
            float sidebarWidth = Mathf.Max(position.width, minSize.x) / 3f;
            view = new ResourceMetadataView(sidebarWidth, syncOnSave, AddressableGroups.GetAvailable(), onProjectAssetPicked);
            legacyPicker = catalog.GetIsSceneCatalog() ? null : new LegacyScenePicker(catalog, onSceneConverted);
            rootVisualElement.Add(toolbar);
            rootVisualElement.Add(view);
        }

        private void openAfterEdits()
        {
            runAfterEdits(openFile);
        }

        private void requestSave()
        {
            RequestSave(MetadataSaveCommand.SAVE);
        }

        private void requestSaveAs()
        {
            RequestSave(MetadataSaveCommand.SAVE_AS);
        }

        private void onProjectAssetPicked(Object asset)
        {
            run(addProjectAsset, asset);
        }

        private void onSceneConverted(ResourceCatalog converted, MetadataSelection node)
        {
            run(openConvertedDocument);

            void openConvertedDocument()
            {
                showDocument(new MetadataDocument(converted, null, getCurrentPath()), this, node);
            }
        }

        private void registerViewEvents()
        {
            view.syncOnSaveChanged += setSyncOnSave;
            view.GetTree().picked += treePicked;
            rootVisualElement.RegisterCallback<KeyDownEvent>(handleBackKey, TrickleDown.TrickleDown);
            registerSceneEvents();
            registerGroupEvents();
            registerAssetEvents();
        }

        private void setSyncOnSave(bool value)
        {
            syncOnSave = value;
        }

        private void registerSceneEvents()
        {
            view.GetScene().addressChanged += onSceneAddressChanged;
            view.GetScene().relatedChanged += onRelatedScenesChanged;
            view.GetScene().addGroup += onAddGroupRequested;
        }

        private void addAndSelectGroup()
        {
            visit(MetadataSelection.Group(addGroup().name));
        }

        private void onSceneAddressChanged(string value)
        {
            edit(setSceneAddress, value);
        }

        private void setSceneAddress(string value)
        {
            catalog.scene = ResourceCatalog.SceneAddress(value);
        }

        private void onRelatedScenesChanged(IEnumerable<string> values)
        {
            edit(catalog.SetRelatedScenes, values);
        }

        private void onAddGroupRequested()
        {
            edit(addAndSelectGroup);
        }

        private ResourceGroupNode addGroup()
        {
            string name = ResourceCatalogEntries.UniqueName(ResourceEditorText.Get("Group"), groupNameExists);
            return catalog.AddGroup(name);
        }

        private bool groupNameExists(string value)
        {
            foreach (var group in catalog.groups.nodes)
                if (group.name == value) return true;
            return false;
        }

        private void registerGroupEvents()
        {
            view.GetGroup().nameChanged += onGroupNameChanged;
            view.GetGroup().priorityChanged += onGroupPriorityChanged;
            view.GetGroup().importLocalFile += onImportRequested;
            view.GetGroup().removeRequested += onRemoveGroupRequested;
        }

        private void onGroupNameChanged(string value)
        {
            edit(renameGroup, value);
        }

        private void onGroupPriorityChanged(int value)
        {
            edit(setGroupPriority, value, true);
        }

        private void setGroupPriority(int priority)
        {
            getSelectedGroup().priority = priority;
        }

        private void onImportRequested()
        {
            run(pickFile);
        }

        private void onRemoveGroupRequested()
        {
            edit(removeGroup);
        }

        private void renameGroup(string name)
        {
            var group = getSelectedGroup();
            string previous = group.name;
            catalog.RenameGroup(group, name);
            history.RenameGroup(previous, group.name);
            selection = MetadataSelection.Group(group.name);
        }

        private void removeGroup()
        {
            catalog.RemoveGroup(getSelectedGroup());
            selection = default;
            memoryScanner.Restart();
        }

        private void registerAssetEvents()
        {
            var fields = view.GetDetails();
            fields.ownerChanged += onOwnerChanged;
            fields.assetChanged += onAssetChanged;
            fields.keyChanged += onKeyChanged;
            fields.modeChanged += onModeChanged;
            fields.functionChanged += onFunctionChanged;
            fields.priorityChanged += onPriorityChanged;
            fields.GetMemory().unitChanged += onUnitChanged;
            fields.folderChanged += onFolderChanged;
            fields.nameChanged += onNameChanged;
            fields.GetAddressables().changed += changeAddressables;
            fields.removeRequested += onRemoveAssetRequested;
        }

        private void onOwnerChanged(string value)
        {
            edit(moveToGroup, value);
        }

        private void onAssetChanged(Object value)
        {
            edit(replaceAsset, value);
        }

        private void onKeyChanged(string value)
        {
            edit(setSelectedKey, value);
        }

        private void setSelectedKey(string key)
        {
            catalog.SetKey(getSelectedIndex(), key);
        }

        private void onModeChanged(ResourcePriorityMode mode)
        {
            changeRow(setMode, mode);
        }

        private static void setMode(ref Resource row, ResourcePriorityMode mode)
        {
            row.priorityMode = mode;
        }

        private void onFunctionChanged(string value)
        {
            changeRow(setFunction, value);
        }

        private static void setFunction(ref Resource row, string value)
        {
            row.priorityFunction = value.Trim();
        }

        private void onPriorityChanged(int value)
        {
            changeRow(setPriority, value);
        }

        private static void setPriority(ref Resource row, int value)
        {
            row.priority = value;
        }

        private void onUnitChanged(string unit)
        {
            changeRow(setUnit, unit);
        }

        private static void setUnit(ref Resource row, string unit)
        {
            row.memoryUnit = unit;
        }

        private void onFolderChanged(string guid, string folder)
        {
            moveAsset(guid, folder, ResourceAssetMover.MoveToFolder);
        }

        private void onNameChanged(string guid, string name)
        {
            moveAsset(guid, name, ResourceAssetMover.RenameAsset);
        }

        private void onRemoveAssetRequested()
        {
            edit(removeAsset);
        }

        private delegate void RowEdit<T>(ref Resource row, T value);

        private void changeRow<T>(RowEdit<T> change, T value)
        {
            int index = getSelectedIndex();
            if (index < 0) return;
            var row = catalog.resources[index];
            change(ref row, value);
            catalog.resources[index] = row;
            view.GetDetails().ShowPriority(row);
            view.GetDetails().GetMemory().Show(row);
            setEdited(true);
        }

        private void moveToGroup(string name)
        {
            var group = catalog.groups.nodes.Find(matchesGroupName);
            catalog.AssignToGroup(selection.asset, group);
            selection = MetadataSelection.Asset(name, selection.asset);
            history.RebindAsset(selection.asset, selection);

            bool matchesGroupName(ResourceGroupNode node)
            {
                return node.name == name;
            }
        }

        private void replaceAsset(Object asset)
        {
            int index = getSelectedIndex();
            var previous = selection.asset;
            entries.SetProjectAsset(index, asset);
            selection = MetadataSelection.Asset(selection.group, catalog.resources[index].resource);
            history.RebindAsset(previous, selection);
            memoryScanner.Restart();
        }

        private void removeAsset()
        {
            catalog.RemoveAsset(getSelectedIndex());
            selection = MetadataSelection.Group(selection.group);
            memoryScanner.Restart();
        }

        private void moveAsset(string guid, string destination, Action<string, string> move)
        {
            if (guid != selection.asset.guid) return;
            edit(moveAndRescan);

            void moveAndRescan()
            {
                move(guid, destination);
                memoryScanner.Restart();
            }
        }

        private void changeAddressables(string address, string label, string group)
        {
            int index = getSelectedIndex();
            if (index < 0) return;
            entries.UpdateAddressables(index, address, label, group);
            view.GetDetails().GetAddressables().ShowLoadKey(catalog.resources[index]);
            setEdited(true);
        }

        private void edit<T>(Action<T> change, T value, bool scrollSelection = false)
        {
            void applyChange()
            {
                change(value);
            }

            edit(applyChange, scrollSelection);
        }

        private void edit(Action change, bool scrollSelection = false)
        {
            try { change(); setEdited(true); view.ShowStatus(""); }
            catch (Exception ex) when (!(ex is ExitGUIException)) { view.ShowStatus(ResourceEditorText.Get(ex.Message)); }
            refreshView(scrollSelection);
        }

        private void treePicked(MetadataSelection node)
        {
            selectNode(node);
            if (legacyPicker != null && legacyPicker.GetHasSelectedChild() && !legacyPicker.GetNeedsOwnerChoice())
                run(legacyPicker.OpenSelection);
        }

        private void selectNode(MetadataSelection node)
        {
            view.CommitEdits();
            if (!view.GetTree().ContainsNode(node)) return;
            visit(node);
            refreshSelection(true);
        }

        private void visit(MetadataSelection next)
        {
            history.Record(selection, next);
            selection = next;
        }

        private void goBack()
        {
            view.CommitEdits();
            if (history.GetHasPrevious()) selection = history.Pop();
            else if (history.TryReturnToFile(returnToFile)) return;
            else if (previousDocument != null)
            {
                var origin = previousDocument;
                previousDocument = null;
                origin.Focus();
                return;
            }
            else if (view.GetTree().TryParent(selection, out var parent)) selection = parent;
            else return;
            refreshSelection(true);
        }

        private bool returnToFile(string path, MetadataSelection node)
        {
            return switchFile(path, node, false);
        }

        private void handleBackKey(KeyDownEvent key)
        {
            if (!MetadataNavigation.IsBackShortcut(key) || (catalog.GetIsSceneCatalog() && MetadataSaveShortcuts.Uses(key))) return;
            if (!history.GetHasPrevious() && !history.GetHasPreviousFile() && previousDocument == null && !view.GetTree().TryParent(selection, out _)) return;
            key.StopPropagation();
            if (!history.GetHasPrevious() && history.GetHasPreviousFile()) runAfterEdits(goBack);
            else goBack();
        }

        private void runAfterEdits(Action command)
        {
            // A delayed field sends its change event after the current UI event finishes.
            if (view.CommitEdits()) view.schedule.Execute(runCommand);
            else run(command);

            void runCommand()
            {
                run(command);
            }
        }

        private void refreshView(bool scrollSelection = false)
        {
            if (view == null) return;
            view.GetSidebar().ShowFile(getCurrentPath(), sourcePath);
            view.GetSidebar().ShowTree(catalog, selection);
            if (!view.GetTree().ContainsNode(selection)) selection = firstNode(catalog);
            history.Reconcile(view.GetTree().ContainsNode, selection);
            refreshSelection(scrollSelection);
        }

        private void refreshSelection(bool scroll)
        {
            view.GetTree().SelectNode(selection, scroll);
            showInspector();
        }

        private void showInspector()
        {
            if (legacyPicker != null)
            {
                legacyPicker.Show(selection);
                string heading = (selection.group ?? ResourceEditorText.GetWindowTitle()).Replace("/", "  ›  ");
                if (getSelectedIndex() >= 0) heading += "  ›  " + (catalog.resources[getSelectedIndex()].GetRuntimeKey() ?? catalog.resources[getSelectedIndex()].assetName);
                view.Inspect(legacyPicker, heading, false);
                return;
            }
            int index = getSelectedIndex();
            if (index >= 0) { showAsset(index); return; }
            if (getSelectedGroup() != null)
            {
                view.Inspect(view.GetGroup(), catalog.scene + "  ›  " + getSelectedGroup().name);
                view.GetGroup().Show(getSelectedGroup());
                return;
            }
            view.Inspect(view.GetScene(), catalog.scene);
            view.GetScene().Show(catalog, fileGuid);
        }

        private void showAsset(int index)
        {
            var row = catalog.resources[index];
            string note = EditorResourceMemory.RefreshAndMeasure(ref row, out Object asset);
            catalog.resources[index] = row;
            view.Inspect(view.GetDetails(), catalog.scene + "  ›  " + selection.group + "  ›  " + row.key);
            view.GetDetails().ShowOwner(selection.group, (from node in catalog.groups.nodes select node.name).ToList());
            view.GetDetails().ShowAsset(row, asset, ResourceFiles.IsEditableLocation(row.assetPath), note);
            view.GetDetails().GetAddressables().Show(row, AddressableGroups.CurrentGroup(row.resource.guid), AddressableGroups.GroupChoices());
        }

        private void onPlayMemoryMeasured(int index, Resource row)
        {
            setEdited(true);
            if (index == getSelectedIndex()) view?.GetDetails().GetMemory().Show(row);
        }

        private void OnProjectChange()
        {
            if (view == null) return;
            view.GetSidebar().ShowFile(getCurrentPath(), sourcePath);
            view.GetScene().ProjectChanged();
            if (catalog.GetIsSceneCatalog() && getSelectedIndex() >= 0) showAsset(getSelectedIndex());
        }

        private void setEdited(bool value)
        {
            hasUnsavedChanges = edited = value;
        }

        private void pickFile()
        {
            string directory = Directory.Exists(lastSourceDirectory) ? lastSourceDirectory : ResourceFiles.GetProjectRoot();
            string source = EditorUtility.OpenFilePanel(ResourceEditorText.Get("Select a resource"), directory, "");
            if (string.IsNullOrEmpty(source)) return;
            if (source.EndsWith(".unitypackage", StringComparison.OrdinalIgnoreCase))
            {
                AssetDatabase.ImportPackage(source, true);
                return;
            }
            try { AddLocalFile(source, chooseImportFolder); }
            catch (OperationCanceledException) { }
        }

        private static string chooseImportFolder()
        {
            string fullPath = EditorUtility.OpenFolderPanel(ResourceEditorText.Get("Choose the project import folder"), Application.dataPath, "");
            if (string.IsNullOrEmpty(fullPath)) return null;
            return ResourceFiles.ToAssetPath(fullPath) ?? throw new IOException(
                ResourceEditorText.Get("Choose a folder in Assets or in an editable embedded package."));
        }

        internal void AddLocalFile(string source, Func<string> chooseFolder = null)
        {
            source = Path.GetFullPath(source);
            lastSourceDirectory = Path.GetDirectoryName(source);
            view?.CommitEdits();
            EditorApplication.LockReloadAssemblies();
            try
            {
                showRegistration(entries.RegisterLocalFile(source, chooseFolder));
            }
            finally
            {
                EditorApplication.UnlockReloadAssemblies();
            }
        }

        private void addProjectAsset(Object asset)
        {
            view.CommitEdits();
            showRegistration(entries.RegisterProjectAsset(asset));
        }

        private void showRegistration((int index, RegistrationChange change) registration)
        {
            var reference = catalog.resources[registration.index].resource;
            var owner = catalog.OwnerOf(reference);
            if (owner == null)
            {
                owner = getSelectedGroup() ?? catalog.groups.nodes.FirstOrDefault() ?? addGroup();
                catalog.AssignToGroup(reference, owner);
            }
            visit(MetadataSelection.Asset(owner.name, reference));
            if (registration.change != RegistrationChange.NONE) setEdited(true);
            refreshView();
            memoryScanner.Restart();
        }

        private static string pickMetadataFile()
        {
            return EditorUtility.OpenFilePanelWithFilters(ResourceEditorText.Get("Open metadata"), Application.dataPath,
                new[] { ResourceEditorText.GetWindowTitle(), ResourceCatalog.EXTENSION + "," + ResourceCatalog.ALTERNATE_EXTENSION + ",json" });
        }

        private void openFile()
        {
            OpenFile(chooseOpenPath());
        }

        internal void OpenFile(string path)
        {
            switchFile(path, default, true);
        }

        private bool switchFile(string path, MetadataSelection initial, bool rememberCurrent)
        {
            if (string.IsNullOrEmpty(path)) return false;
            if (samePath(getCurrentPath(), path)) return true;
            var document = MetadataDocument.Read(path);
            if (isCurrentDraft(document)) return true;
            view?.CommitEdits();
            if (!canLeaveDocument()) return false;
            // Saving an untitled document can make the selected path its current file.
            if (samePath(getCurrentPath(), path)) return true;
            if (rememberCurrent) history.RecordFile(getCurrentPath(), fileGuid, selection);
            setDocument(document, initial);
            CreateGUI();
            return true;
        }

        private bool canLeaveDocument()
        {
            if (!edited) return true;
            switch (confirmChanges(titleContent.text, saveChangesMessage))
            {
                case UnsavedChangesChoice.SAVE:
                    return save(MetadataSaveCommand.SAVE);
                case UnsavedChangesChoice.DISCARD:
                    return true;
                default:
                    return false;
            }
        }

        private void bindDocument(ResourceCatalog value, string path)
        {
            catalog = value;
            createServices();
            filePath = path;
            string assetPath = string.IsNullOrEmpty(path) ? null : ResourceFiles.ToAssetPath(Path.GetFullPath(path));
            fileGuid = assetPath == null ? null : ResourceFiles.GuidAt(assetPath);
            updateWindowText();
        }

        internal void RequestSave(MetadataSaveCommand command)
        {
            if (catalog.GetIsSceneCatalog()) run(saveDocument);

            void saveDocument()
            {
                save(command);
            }
        }

        private bool save(MetadataSaveCommand command)
        {
            view?.CommitEdits();
            string path = getCurrentPath();
            if (command == MetadataSaveCommand.SAVE_AS || !File.Exists(path))
                path = chooseSavePath(new MetadataSaveDialog(path, sourcePath, catalog.scene));
            if (string.IsNullOrEmpty(path)) return false;
            WriteDocument(path);
            return true;
        }

        internal void WriteDocument(string path)
        {
            var draft = ResourceCatalogFile.Parse(catalog.ToJson(false, ResourceEditorText.Get));
            var notes = new List<string>();
            ResourceCatalogFile.Save(draft, path, syncOnSave, notes);
            sourcePath = sourceScene = null;
            bindDocument(draft, path);
            refreshView();
            memoryScanner?.Restart();
            string status = ResourceEditorText.Get("Metadata saved");
            if (notes.Count > 0)
            {
                status += " · " + ResourceEditorText.Format("Items to review in the Console: {0}", notes.Count);
                Debug.LogWarning(status + "\n" + string.Join("\n", notes));
            }
            view?.ShowStatus(status);
            base.SaveChanges();
            setEdited(false);
        }

        public override void DiscardChanges()
        {
            setEdited(false);
            base.DiscardChanges();
        }

        public override void SaveChanges()
        {
            if (!save(MetadataSaveCommand.SAVE)) throw new OperationCanceledException(ResourceEditorText.Get("Cancel"));
        }

        private static void run<T>(Action<T> operation, T argument)
        {
            void invoke()
            {
                operation(argument);
            }

            run(invoke);
        }

        private static void run(Action operation)
        {
            try
            {
                operation();
            }
            catch (Exception ex) when (!(ex is ExitGUIException))
            {
                EditorUtility.DisplayDialog(ResourceEditorText.GetWindowTitle(), ex.Message, ResourceEditorText.Get("OK"));
            }
        }
    }
}
