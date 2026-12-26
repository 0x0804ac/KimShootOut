using ShootOut.Core;
using UnityEngine;

namespace ShootOut.Core
{
    public class RangeVariable<T>
    {
        public T min;
        public T max;

        public RangeVariable(T min, T max)
        {
            this.min = min;
            this.max = max;
        }
    }
}