using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;


namespace ShootOut.Core.Input
{
    public sealed partial class InputManager : CoreSystem<InputManager>
    {
        private GameInput gameInput = null;
        private List<Action> clearMapCache = new List<Action>();

        private InputManager()
        {
            clearCache();
            init();
        }


        private void init()
        {
            if (gameInput != null)
            {
                Debug.LogError("[InputManager] called init() 2 times.");
                return;
            }

            gameInput = new GameInput();

            MethodInfo registerMethod = typeof(InputManager).GetMethod(
                nameof(registerInternal),
                BindingFlags.Instance | BindingFlags.NonPublic);

            PropertyInfo[] properties = gameInput.GetType().GetProperties(
                BindingFlags.Public | BindingFlags.Instance);

            foreach (PropertyInfo property in properties)
            {
                if (property.PropertyType.IsValueType && property.PropertyType.Name == $"{property.Name}Actions")
                {
                    object actionMapStruct = property.GetValue(gameInput);

                    MethodInfo getMethod = property.PropertyType.GetMethod("Get", BindingFlags.Public | BindingFlags.Instance);
                    InputActionMap rawActionMap = getMethod?.Invoke(actionMapStruct, null) as InputActionMap;

                    MethodInfo genericRegister = registerMethod.MakeGenericMethod(property.PropertyType);
                    genericRegister.Invoke(this, new object[] { actionMapStruct, rawActionMap });
                }
            }

            gameInput.Enable();
        }

        private void registerInternal<T>(T actionMap, InputActionMap rawActionMap) where T : struct
        {
            MapCache<T>.value = actionMap;
            MapCache<T>.rawActionMap = rawActionMap;
            MapCache<T>.isRgisterd = true;

            clearMapCache.Add(resetCache<T>);
        }

        private void clearCache()
        {
            foreach (Action action in clearMapCache)
            {
                action?.Invoke();
            }
            clearMapCache.Clear();
        }

        private void resetCache<T>() where T : struct
        {
            MapCache<T>.value = default;
            MapCache<T>.rawActionMap = null;
            MapCache<T>.isRgisterd = false;
        }

        public T GetMap<T>() where T : struct
        {
            return MapCache<T>.value;
        }

        public override void Dispose()
        {
            clearCache();
            gameInput.Dispose();
        }

        public void EnableActionMap<T>() where T : struct
        {
            if (MapCache<T>.isRgisterd)
            {
                MapCache<T>.rawActionMap?.Enable();
            }
        }

        public void DisableActionMap<T>() where T : struct
        {
            if (MapCache<T>.isRgisterd)
            {
                MapCache<T>.rawActionMap?.Disable();
            }
        }

        public InputSubscription SubscribeCallback<TActionMap>(
            Func<TActionMap, InputAction> actionSelector,
            Action<InputAction.CallbackContext> callback,
            EActionState actionState = EActionState.Performed
            )
            where TActionMap : struct
        {
            if (!MapCache<TActionMap>.isRgisterd)
            {
                return default;
            }

            InputAction action = actionSelector(MapCache<TActionMap>.value);

            InputSubscription subscription = new InputSubscription(
                action,
                callback,
                actionState
                );

            return subscription;
        }
    }
}
