using System;
using UnityEngine.UIElements;
using Utils;

namespace ResourceMetadataTool.Editor
{
    internal static class MetadataButtonExtensions
    {
        internal static void BindClick(this Button button, Action command)
        {
            button.BindClick(invokeAction, command);
        }

        private static void invokeAction(Action action)
        {
            action();
        }

        internal static void BindClick<TArg>(this Button button, Action<TArg> callback, TArg argument)
        {
            UI.ButtonBinding<TArg> binding = null;

            void bind()
            {
                binding ??= new UI.ButtonBinding<TArg>(button, callback, argument);
            }

            button.RegisterCallback<AttachToPanelEvent>(onAttach);
            button.RegisterCallback<DetachFromPanelEvent>(onDetach);
            if (button.panel != null) bind();

            void onAttach(AttachToPanelEvent _)
            {
                bind();
            }

            void onDetach(DetachFromPanelEvent _)
            {
                binding?.Dispose();
                binding = null;
            }
        }
    }
}
