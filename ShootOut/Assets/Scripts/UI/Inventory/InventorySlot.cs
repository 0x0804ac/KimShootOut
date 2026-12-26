using UnityEngine;
using UnityEngine.UIElements;

namespace ShootOut.UI
{
    public class InventorySlot
    {
        private Image augmetImage;

        public InventorySlot(VisualElement root)
        {
            augmetImage = root.Q<Image>("AugmentImage");
        }
    }
}

