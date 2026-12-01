using System;
using UnityEngine;

namespace ShootOut.Option
{
    [Serializable]
    public sealed class VideoOption
    {
        public FullScreenMode screenMode;
        public ResolutionOption resolution;
        
        public VideoOption(FullScreenMode screenMode, ResolutionOption resolution)
        {
            this.screenMode = screenMode;
            this.resolution = resolution;
        }
    }
}
