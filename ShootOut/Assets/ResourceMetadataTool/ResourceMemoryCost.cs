using System;

namespace ResourceMetadataTool
{
    [Serializable]
    public struct ResourceMemoryCost : IEquatable<ResourceMemoryCost>
    {
        public long cpuBytes;
        public long gpuBytes;

        public ResourceMemoryCost(long cpuBytes, long gpuBytes)
        {
            if (cpuBytes < 0 || gpuBytes < 0)
                throw new ArgumentOutOfRangeException();
            this.cpuBytes = cpuBytes;
            this.gpuBytes = gpuBytes;
        }

        public (decimal cpu, decimal gpu) GetMegabytes()
        {
            return displayValues(ResourceSize.MB);
        }

        public (decimal cpu, decimal gpu) GetGigabytes()
        {
            return displayValues(ResourceSize.GB);
        }

        private (decimal, decimal) displayValues(string unit)
        {
            return (ResourceSize.DisplayValue(cpuBytes, unit), ResourceSize.DisplayValue(gpuBytes, unit));
        }

        public bool Fits(ResourceMemoryCost available)
        {
            return cpuBytes <= available.cpuBytes && gpuBytes <= available.gpuBytes;
        }

        public bool Equals(ResourceMemoryCost other)
        {
            return cpuBytes == other.cpuBytes && gpuBytes == other.gpuBytes;
        }

        public ResourceMemoryCost Add(ResourceMemoryCost other)
        {
            return new ResourceMemoryCost(checked(cpuBytes + other.cpuBytes), checked(gpuBytes + other.gpuBytes));
        }

        public ResourceMemoryCost RemainingAfter(ResourceMemoryCost used)
        {
            return new ResourceMemoryCost(Math.Max(0, cpuBytes - used.cpuBytes), Math.Max(0, gpuBytes - used.gpuBytes));
        }

        public static ResourceMemoryCost Min(ResourceMemoryCost a, ResourceMemoryCost b)
        {
            return new ResourceMemoryCost(Math.Min(a.cpuBytes, b.cpuBytes), Math.Min(a.gpuBytes, b.gpuBytes));
        }
    }
}
