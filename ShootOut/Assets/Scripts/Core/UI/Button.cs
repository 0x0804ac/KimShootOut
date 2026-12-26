using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace ShootOut.Core
{
    public static partial class UI
    {
        public sealed class ButtonBinding<TArg> : IDisposable
        {
            private Button button;
            private readonly Action<TArg> callback;
            private readonly TArg arg;
            private readonly Action handler;

            public ButtonBinding(Button button, Action<TArg> callback, TArg arg)
            {
                this.button = button;
                this.callback = callback;
                this.arg = arg;

                handler = execute;
                this.button.clicked += handler;
            }

            private void execute()
            {
                callback(arg);
            }

            public void Dispose()
            {
                if (button == null)
                {
                    return;
                }

                button.clicked -= handler;
                button = null;
            }
        }
    }
}