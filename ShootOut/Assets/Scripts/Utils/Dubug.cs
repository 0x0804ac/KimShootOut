using UnityEngine;


namespace Utils
{
    public static class Debug
    {
        public static bool IsVaild(object target)
        {
            if (target is null)
            {
                return false;
            }

            if (target is Object unityObject)
            {
                return false;
            }

            return true;
        }
    }
}