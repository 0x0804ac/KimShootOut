using System;
using UnityEngine.InputSystem;

namespace ShootOut.Core.Input
{
    public struct InputSubscription: IDisposable
    {
        private InputAction action;
        private Action<InputAction.CallbackContext> callback;
        private EActionState actionState;


        public InputSubscription(
            InputAction action, 
            Action<InputAction.CallbackContext> callback, 
            EActionState actionState)
        {
            this.action = action;
            this.actionState = actionState;
            this.callback = callback;

            subscribeCallback();
        }

        private void subscribeCallback()
        {
            switch(actionState)
            {
                case EActionState.Started:
                    action.started += callback;
                    break;

                case EActionState.Performed:
                    action.performed += callback;
                    break;
                case EActionState.Canceled:
                    action.canceled += callback;
                    break;
            }
        }

        private void unsubscribeCallback()
        {
            switch (actionState)
            {
                case EActionState.Started:
                    action.started -= callback;
                    break;

                case EActionState.Performed:
                    action.performed -= callback;
                    break;
                case EActionState.Canceled:
                    action.canceled -= callback;
                    break;
            }
        }

        public void Dispose()
        {
            unsubscribeCallback();
        }
    }
}