using System;

namespace ShootOut.Option
{
    [Flags]
    public enum EOptionCategory
    {
        None = 0,

        Language = 1 << 0,
        Video = 1 << 1,
        Audio = 1 << 2,
        Control = 1 << 3,

        All = Language | Video | Audio | Control
    }
}
