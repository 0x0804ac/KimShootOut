using System;

namespace ShootOut.Option
{
    [Serializable]
    public sealed class ResolutionOption
    {
        public int width;
        public int height;
        public uint numerator;
        public uint denominator;

        public ResolutionOption(int width, int height, uint numerator, uint denominator)
        {
            this.width = width;
            this.height = height;
            this.numerator = numerator;
            this.denominator = denominator;
        }

        public double GetRefreshRate()
        {
            if (denominator == 0)
            {
                return 0;
            }

            return (double)numerator / denominator;
        }
    }
}
