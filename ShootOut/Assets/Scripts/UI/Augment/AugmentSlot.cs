using System;
using UnityEngine;
using UnityEngine.UIElements;
using Random = UnityEngine.Random;

namespace ShootOut.UI
{
    public class AugmentSlot : IDisposable
    {
        private VisualElement root;
        private Image image;
        private Label info;
        private Button reroll;

        public AugmentSlot(TemplateContainer slot)
        {
            init(slot);
            checkValid();
            registerEvents();
        }

        private void init(TemplateContainer slot)
        {
            root = slot;
            image = slot.Q<Image>("Image");
            info = slot.Q<Label>("Info");
            reroll = slot.Q<Button>("Reroll");
        }

        private void checkValid()
        {
            Debug.Assert(root != null);
            Debug.Assert(image != null);
            Debug.Assert(info != null);
            Debug.Assert(reroll != null);
        }

        private void registerEvents()
        {
            reroll.clicked += onRerollClick;
        }

        private void unregisterEvents()
        {
            reroll.clicked -= onRerollClick;
        }

        private void onRerollClick()
        {
            image.style.opacity = Random.Range(0f, 1f);
        }

        public void Dispose()
        {
            unregisterEvents();
        }
    }
}

