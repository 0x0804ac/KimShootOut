using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace ResourceMetadataTool.Editor
{
    internal readonly struct LoadedResourceMemory
    {
        internal readonly long nativeBytes;
        internal readonly ResourceMemoryCost cost;

        private LoadedResourceMemory(long bytes, ResourceMemoryCost cost)
        {
            nativeBytes = bytes;
            this.cost = cost;
        }

        internal void Apply(ref Resource row)
        {
            row.memorySizeBytes = nativeBytes;
            row.loadMemory = cost;
            row.hasLoadMemory = true;
        }

        internal static LoadedResourceMemory Measure(Object asset)
        {
            if (!ResourceFiles.IsRuntimeAsset(asset)) return default;
            long native = Profiler.GetRuntimeMemorySizeLong(asset);
            if (native <= 0) return default;
            var cost = costOf(asset, native);
            var seen = new HashSet<Object> { asset };
            foreach (Object dependency in EditorUtility.CollectDependencies(new[] { asset }))
                if (ResourceFiles.IsRuntimeAsset(dependency) && seen.Add(dependency))
                    cost = cost.Add(costOf(dependency, Profiler.GetRuntimeMemorySizeLong(dependency)));
            return new LoadedResourceMemory(native, cost);
        }

        private static ResourceMemoryCost costOf(Object asset, long native)
        {
            // Native size is a conservative CPU reservation. Drivers do not expose split residency per Unity object.
            native = Math.Max(0, native);
            if (asset is Mesh mesh) return new ResourceMemoryCost(native, meshBytes(mesh));
            if (asset is Texture texture) return new ResourceMemoryCost(native, textureBytes(texture, native));
            bool driverObject = asset is Material || asset is Shader || asset is ComputeShader || asset is Sprite;
            return new ResourceMemoryCost(native, driverObject ? native : 0);
        }

        private static long meshBytes(Mesh mesh)
        {
            long stride = 0;
            for (int i = 0; i < mesh.vertexBufferCount; i++) stride += mesh.GetVertexBufferStride(i);
            long indices = 0;
            for (int i = 0; i < mesh.subMeshCount; i++)
                indices = Math.Max(indices, (long)mesh.GetIndexStart(i) + mesh.GetIndexCount(i));
            int indexSize = mesh.indexFormat == IndexFormat.UInt16 ? 2 : 4;
            return checked(mesh.vertexCount * stride + indices * indexSize);
        }

        private static long textureBytes(Texture texture, long fallback)
        {
            if (texture is RenderTexture target) return renderTargetBytes(target, fallback);
            int layers = 1;
            int depth = 1;
            switch (texture)
            {
                case CubemapArray cubes: layers = checked(cubes.cubemapCount * 6); break;
                case Cubemap _: layers = 6; break;
                case Texture2DArray array: layers = array.depth; break;
                case Texture3D volume: depth = volume.depth; break;
                case Texture2D _: break;
                default: return fallback;
            }
            if (texture.graphicsFormat == GraphicsFormat.None) return fallback;
            return imageBytes(texture, depth, texture.graphicsFormat) * layers;
        }

        private static long renderTargetBytes(RenderTexture target, long fallback)
        {
            int depth = target.dimension == TextureDimension.Tex3D ? target.volumeDepth : 1;
            int layers = target.dimension == TextureDimension.Tex3D ? 1 : Math.Max(1, target.volumeDepth);
            if (target.dimension == TextureDimension.Cube || target.dimension == TextureDimension.CubeArray) layers *= 6;
            long color = imageBytes(target, depth, target.graphicsFormat);
            long zBuffer = imageBytes(target, depth, target.depthStencilFormat);
            int samples = Math.Max(1, target.antiAliasing);
            long resolve = samples > 1 && !target.bindTextureMS ? color : 0;
            long bytes = checked(((color + zBuffer) * samples + resolve) * layers);
            return bytes == 0 ? fallback : bytes;
        }

        private static long imageBytes(Texture texture, int depth, GraphicsFormat format)
        {
            if (format == GraphicsFormat.None) return 0;
            return ImageBytes(texture.width, texture.height, depth, format, Math.Max(1, texture.mipmapCount));
        }

        internal static long ImageBytes(int width, int height, int depth, GraphicsFormat format, int levels)
        {
            long total = 0;
            for (int level = 0; level < levels; level++)
            {
                long slice = blockCount(width, GraphicsFormatUtility.GetBlockWidth(format)) *
                    blockCount(height, GraphicsFormatUtility.GetBlockHeight(format)) * GraphicsFormatUtility.GetBlockSize(format);
                // Unity handles minimum compressed footprints. Its single-level result is limited to UInt32.
                if (slice <= uint.MaxValue) slice = GraphicsFormatUtility.ComputeMipmapSize(width, height, format);
                total = checked(total + slice * depth);
                width = Math.Max(1, width / 2);
                height = Math.Max(1, height / 2);
                depth = Math.Max(1, depth / 2);
            }
            return total;
        }

        private static long blockCount(int pixels, uint blockSize)
        {
            return ((long)pixels + blockSize - 1) / blockSize;
        }
    }
}
