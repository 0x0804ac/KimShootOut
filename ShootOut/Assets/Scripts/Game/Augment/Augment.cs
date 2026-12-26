using UnityEngine;
using UnityEngine.UIElements;


namespace ShootOut.Game
{
    public abstract partial class Augment
    {
        protected VisualElement root;
        protected Image image;
        protected string name;
        protected AugmentInfo info;

        public Augment()
        {
            Debug.Assert(root != null);
            Debug.Assert(image != null);
            Debug.Assert(name != null);
            Debug.Assert(info != null);
        }

        public abstract void Update();

        public AugmentInfo GetInfo()
        {
            return info;
        }
    }

}