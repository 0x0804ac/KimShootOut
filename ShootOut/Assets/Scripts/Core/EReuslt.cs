using UnityEngine;

namespace ShootOut.Core
{
    public enum EResult
    {
        FAILED,
        SUCCESS,
        NOT_DEFINED,
    }

    public static class Result
    {
        public static void Check(EResult result)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (result != EResult.SUCCESS)
            {
                Debug.LogError($"Operation failed: {result}");
            }
#endif
        }
    }
}