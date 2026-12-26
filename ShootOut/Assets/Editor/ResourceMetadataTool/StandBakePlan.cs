using System;
using System.Collections.Generic;
using System.IO;
using ShootOut.Core.Resources;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ShootOut.Editor.ResourceMetadataTool
{
    // 첫 적용 범위는 Test의 관중석 메시 쌍이다. 이름과 배치 개수에 의존하지 않는다.
    internal sealed class StandBakePlan
    {
        internal const string SceneGuid = "ccaa2c84bccbb494db62f7f7874937f3";
        internal const string CatalogGuid = "ee4eecc2fc8f043409f300592c137ee0";
        private const string LowGuid = "881cb71f0c1d4f04fa9c291b8cc9c781";
        private const string HighGuid = "e260a5fc06022bc48bcbde1001754574";

        private readonly List<MeshFilter> stands = new();
        private Camera camera;
        private Mesh low;
        private TextAsset catalog;
        private string groupName;
        private string key;
        private bool streaming;
        private string reason;

        internal string GetReport()
        {
            string mode = streaming ? "Asset Streaming" : "Static";
            return $"Test / {mode} ({stands.Count}) — {reason}";
        }

        internal static StandBakePlan Analyze(Scene scene)
        {
            var plan = new StandBakePlan();
            plan.reason = plan.inspect(scene);
            return plan;
        }

        private string inspect(Scene scene)
        {
            var high = load<Mesh>(HighGuid);
            low = load<Mesh>(LowGuid);
            var roots = scene.GetRootGameObjects();
            foreach (var root in roots)
            {
                foreach (var candidate in root.GetComponentsInChildren<Camera>(true))
                {
                    if (candidate.CompareTag("MainCamera"))
                    {
                        camera = candidate;
                    }
                }
                foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (filter.sharedMesh == high)
                    {
                        stands.Add(filter);
                    }
                }
            }

            if (stands.Count == 0 || camera == null || camera.orthographic)
            {
                return "No eligible stands or perspective camera.";
            }

            long difference = bytes(high) - bytes(low);
            if (difference < 512 * 1024 || triangles(low) * 2 > triangles(high))
            {
                return "Below the geometry thresholds.";
            }
            if (high.subMeshCount != low.subMeshCount || high.bounds != low.bounds
                || !low.HasVertexAttribute(VertexAttribute.Normal) || !low.HasVertexAttribute(VertexAttribute.TexCoord0))
            {
                return "Incompatible Low / High pair.";
            }

            var aim = new Pose(camera.transform.position, camera.transform.rotation);
            var view = new StreamingView(camera, aim, camera.fieldOfView);
            // Test의 수비 대기 시점. 실제 킥에서는 CameraAction이 보정한 시야를 전달한다.
            var keeper = new Pose(new Vector3(-48.35f, 1.5354f, -1.2483f), Quaternion.Euler(0f, 180f, 0f) * aim.rotation);
            var defense = new StreamingView(camera, keeper, camera.fieldOfView);
            float aimHeight = 0f;
            float defenseHeight = 0f;
            foreach (var stand in stands)
            {
                var renderer = stand.GetComponent<MeshRenderer>();
                if (renderer == null || stand.transform.parent != null || stand.transform.childCount != 0
                    || stand.GetComponents<Component>().Length != 3 || stand.gameObject.isStatic
                    || renderer.sharedMaterials.Length != low.subMeshCount || renderer.additionalVertexStreams != null
                    || renderer.lightmapIndex >= 0 && renderer.lightmapIndex < 65534)
                {
                    return $"{stand.name} requires the original hierarchy or mesh.";
                }
                if (stand.gameObject.activeSelf && renderer.enabled)
                {
                    aimHeight = Mathf.Max(aimHeight, view.GetScreenHeight(renderer.bounds));
                    defenseHeight = Mathf.Max(defenseHeight, defense.GetScreenHeight(renderer.bounds));
                }
            }
            string metrics = $"{difference / 1024f:F1} KiB, aim {aimHeight:P0}, defense {defenseHeight:P0}";
            if (Mathf.Max(aimHeight, defenseHeight) < StreamingView.HighThreshold
                || Mathf.Min(aimHeight, defenseHeight) > StreamingView.LowThreshold)
            {
                return metrics + " (no quality transition)";
            }
            if (hasExternalReference(roots, high))
            {
                return "A resident component references a stand or the High mesh.";
            }

            catalog = load<TextAsset>(CatalogGuid);
            foreach (var group in ResourceConfig.Read(catalog).GetGroups())
            {
                foreach (var entry in group.resources)
                {
                    if (entry.resource.guid != HighGuid)
                    {
                        continue;
                    }
                    var registered = ResourceFiles.GetEntry(entry.key, high);
                    if (entry.loadKey != registered.loadKey || group.resources.Length != 1 || string.IsNullOrEmpty(entry.loadKey))
                    {
                        throw new InvalidDataException("StandHigh needs its own valid Addressables detail group.");
                    }
                    groupName = group.name;
                    key = entry.key;
                    streaming = true;
                    return metrics;
                }
            }
            throw new InvalidDataException("Stadium.resmeta has no StandHigh entry.");
        }

        // 외부 스크립트나 다른 렌더러가 High를 유지하면 공유 집합 전체를 보호한다.
        private bool hasExternalReference(GameObject[] roots, Mesh high)
        {
            var protectedObjects = new HashSet<Object> { high };
            foreach (var stand in stands)
            {
                protectedObjects.Add(stand.gameObject);
                foreach (var component in stand.GetComponents<Component>())
                {
                    protectedObjects.Add(component);
                }
            }
            foreach (var root in roots)
            {
                foreach (var component in root.GetComponentsInChildren<Component>(true))
                {
                    if (component == null || protectedObjects.Contains(component))
                    {
                        continue;
                    }
                    using var data = new SerializedObject(component);
                    var property = data.GetIterator();
                    while (property.Next(true))
                    {
                        if (property.propertyType == SerializedPropertyType.ObjectReference
                            && protectedObjects.Contains(property.objectReferenceValue))
                        {
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        internal void Apply()
        {
            if (!streaming)
            {
                return;
            }

            var targets = new AssetStreaming[stands.Count];
            for (int i = 0; i < stands.Count; i++)
            {
                var stand = stands[i];
                var area = stand.GetComponent<MeshRenderer>().bounds;
                var target = stand.gameObject.AddComponent<AssetStreaming>();
                target.SetSource(stand, low, area, catalog, groupName, key);
                targets[i] = target;
            }
            camera.gameObject.AddComponent<WorldStreaming>().SetAssets(targets);
        }

        private static T load<T>(string guid) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
            if (asset == null)
            {
                throw new InvalidDataException($"Missing {typeof(T).Name} ({guid}).");
            }
            return asset;
        }

        private static long bytes(Mesh mesh)
        {
            long size = 0;
            for (int i = 0; i < mesh.vertexBufferCount; i++)
            {
                size += (long)mesh.vertexCount * mesh.GetVertexBufferStride(i);
            }
            return size + triangles(mesh) * 3 * (mesh.indexFormat == IndexFormat.UInt16 ? 2 : 4);
        }

        private static long triangles(Mesh mesh)
        {
            long count = 0;
            for (int i = 0; i < mesh.subMeshCount; i++)
            {
                if (mesh.GetTopology(i) != MeshTopology.Triangles)
                {
                    throw new InvalidDataException($"Unsupported topology on {mesh.name}.");
                }
                count += mesh.GetIndexCount(i) / 3;
            }
            return count;
        }
    }
}
