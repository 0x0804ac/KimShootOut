using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ResourceMetadataTool.Editor
{
    internal static class EditorResourceMemory
    {
        internal static string RefreshAndMeasure(ref Resource row, out Object asset)
        {
            row.memoryUnit = ResourceSize.DisplayUnit(row.memoryUnit);
            asset = null;
            try
            {
                asset = ResourceFiles.RefreshMetadata(ref row);
                if (!ResourceFiles.IsRuntimeAsset(asset))
                {
                    row.ClearSize();
                    return ResourceEditorText.Get("No loadable Unity resource was found.");
                }
                if (row.measuredInPlayMode && row.memorySizeBytes > 0 && row.hasLoadMemory &&
                    row.measuredAssetHash == AssetDatabase.GetAssetDependencyHash(row.assetPath).ToString())
                    return null;

                row.ClearSize();
                var sample = LoadedResourceMemory.Measure(asset);
                if (sample.nativeBytes <= 0)
                    return ResourceEditorText.Get("The Unity Profiler could not determine the native memory size.");
                sample.Apply(ref row);
                return null;
            }
            catch (IOException ex) { return ex.Message; }
            catch (UnauthorizedAccessException ex) { return ex.Message; }
            catch (UnityException ex) { return ex.Message; }
        }

        internal static void RefreshResources(ResourceCatalog data, List<string> notes)
        {
            for (int i = 0; i < data.resources.Count; i++)
            {
                Resource row = data.resources[i];
                string problem = RefreshAndMeasure(ref row, out _);
                if (problem != null)
                    notes.Add((string.IsNullOrEmpty(row.assetPath) ? row.resource.guid : row.assetPath) + " — " + problem);
                data.resources[i] = row;
            }
        }
    }
}
