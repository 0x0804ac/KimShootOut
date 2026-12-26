using Object = UnityEngine.Object;

namespace ShootOut.Core.Pool
{
    public partial class PoolManager : CoreSystem<PoolManager>
    {
        private static class TypeCache<T> where T: Object
        {
            public static T value;
            public static bool isRgisterd = false;
        }

    }
}
