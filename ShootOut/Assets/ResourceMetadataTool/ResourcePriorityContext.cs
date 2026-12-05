namespace ResourceMetadataTool
{
    public readonly struct ResourcePriorityContext
    {
        private readonly string scene;
        private readonly string group;
        private readonly int groupPriority;
        private readonly Resource asset;

        public string GetScene()
        {
            return scene;
        }

        public string GetGroup()
        {
            return group;
        }

        public int GetGroupPriority()
        {
            return groupPriority;
        }

        public Resource GetAsset()
        {
            return asset;
        }

        public ResourcePriorityContext(string scene, ResourceGroupNode group, Resource asset)
        {
            this.scene = scene;
            this.group = group?.name;
            groupPriority = group?.priority ?? 0;
            this.asset = asset;
        }
    }
}
