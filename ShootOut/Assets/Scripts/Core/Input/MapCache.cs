
using UnityEngine.InputSystem;

namespace ShootOut.Core.Input
{
    public sealed partial class InputManager : CoreSystem<InputManager>
    {
        private static class MapCache<T> where T : struct
        {
            public static T value;
            public static InputActionMap rawActionMap;
            public static bool isRgisterd = false;
        }
    }
}
