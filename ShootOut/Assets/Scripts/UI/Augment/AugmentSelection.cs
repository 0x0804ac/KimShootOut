using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace ShootOut.UI
{
    public class AugmentSelection: IDisposable
    {
        private const int augmentCount = 3;
        private VisualElement augmentContainer;

        private AugmentSlot[] augmentSlots;
        private Button show;

        public AugmentSelection(VisualElement viewport)
        {
            init(viewport);
            checkValid();
            registerEvents();
        }

        private void init(VisualElement viewport)
        {
            augmentContainer = viewport.Q<VisualElement>("AugmentContainer");
            augmentContainer.style.display = DisplayStyle.Flex;

            show = viewport.Q<Button>("Show");

            augmentSlots = new AugmentSlot[augmentCount];

            for (int i = 0; i < augmentSlots.Length; i++)
            {
                AugmentSlot slot = new AugmentSlot(viewport.Q<TemplateContainer>($"AugmentSlot{i + 1}"));
                augmentSlots[i] = slot;
            }
        }

        private void registerEvents()
        {
            show.clicked += onShowClicked;
        }

        private void unregisterEvents()
        {
            show.clicked -= onShowClicked;  
        }

        private bool isContainerVisible()
        {
            return augmentContainer.style.display == DisplayStyle.Flex ? true : false;
        }

        private void checkValid()
        {
            Debug.Assert(augmentContainer != null);
            Debug.Assert(augmentSlots != null);
            Debug.Assert(show != null); 
        }

        public void Dispose()
        {
            unregisterEvents(); 
        }

        private void onShowClicked()
        {
            augmentContainer.style.display = isContainerVisible() ? DisplayStyle.None : DisplayStyle.Flex;
        }
    }
}