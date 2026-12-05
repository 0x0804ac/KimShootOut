using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ResourceMetadataTool.Editor
{
    internal sealed class PlayModeMemoryScanner : IDisposable
    {
        private readonly Func<ResourceCatalog> currentCatalog;
        private readonly Action<int, Resource> onMeasured;
        private int generation;

        internal PlayModeMemoryScanner(Func<ResourceCatalog> currentCatalog, Action<int, Resource> onMeasured)
        {
            this.currentCatalog = currentCatalog;
            this.onMeasured = onMeasured;
            EditorApplication.playModeStateChanged += onPlayModeChanged;
            SceneManager.sceneLoaded += onSceneLoaded;
        }

        public void Dispose()
        {
            generation++;
            EditorApplication.playModeStateChanged -= onPlayModeChanged;
            SceneManager.sceneLoaded -= onSceneLoaded;
        }

        internal void Restart()
        {
            generation++;
            if (Application.isPlaying)
                _ = scanAsync(generation);
        }

        private void onPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode)
                Restart();
            else if (state == PlayModeStateChange.ExitingPlayMode)
                generation++;
        }

        private void onSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Restart();
        }

        private bool isCurrent(int scan)
        {
            return scan == generation && Application.isPlaying;
        }

        private async Task scanAsync(int scan)
        {
            var references = currentCatalog().resources.Select(getReference).ToArray();
            var sceneSizes = PlayModeMemory.MeasureSceneReferences(references);
            foreach (var reference in references)
            {
                if (!isCurrent(scan))
                    return;
                try
                {
                    sceneSizes.TryGetValue(reference, out var sceneSample);
                    await measureResourceAsync(reference, sceneSample, scan);
                }
                catch (Exception ex)
                {
                    if (isCurrent(scan))
                        Debug.LogWarning(ResourceEditorText.Format("Play mode memory measurement failed for {0}. {1}",
                            ResourceFiles.ExistingPath(reference.guid) ?? reference.guid, ex.Message));
                }
            }
        }

        private static ResourceAssetReference getReference(Resource row)
        {
            return row.resource;
        }

        private async Task measureResourceAsync(ResourceAssetReference reference, LoadedResourceMemory sample, int scan)
        {
            var rows = currentCatalog().resources;
            int index = rows.FindIndex(matchesReference);
            string path = ResourceFiles.ExistingPath(reference.guid);
            if (index < 0 || path == null || AssetDatabase.IsValidFolder(path))
                return;

            string hash = AssetDatabase.GetAssetDependencyHash(path).ToString();
            if (sample.nativeBytes <= 0)
            {
                Resource row = rows[index];
                row.assetPath = path;
                if (reference.localFileId != 0)
                    ResourceFiles.RefreshMetadata(ref row);
                sample = await PlayModeMemory.MeasureCostAsync(row);
            }
            if (sample.nativeBytes > 0 && isCurrent(scan))
                applyMeasurement(reference, hash, sample);

            bool matchesReference(Resource row)
            {
                return row.resource.Equals(reference);
            }
        }

        private void applyMeasurement(ResourceAssetReference reference, string hash, LoadedResourceMemory sample)
        {
            // 로드 중 행이 삭제되거나 파일이 다시 임포트될 수 있습니다.
            var rows = currentCatalog().resources;
            int index = rows.FindIndex(matchesReference);
            string path = ResourceFiles.ExistingPath(reference.guid);
            if (index < 0 || path == null || hash != AssetDatabase.GetAssetDependencyHash(path).ToString())
                return;

            Resource row = rows[index];
            if (row.measuredInPlayMode && row.measuredAssetHash == hash && row.memorySizeBytes == sample.nativeBytes &&
                row.hasLoadMemory && row.loadMemory.Equals(sample.cost))
                return;
            sample.Apply(ref row);
            row.measuredInPlayMode = true;
            row.measuredAssetHash = hash;
            rows[index] = row;
            onMeasured(index, row);

            bool matchesReference(Resource row)
            {
                return row.resource.Equals(reference);
            }
        }
    }
}
