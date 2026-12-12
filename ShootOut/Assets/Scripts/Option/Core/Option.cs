using System;

namespace ShootOut.Option
{
    [Serializable]
    public sealed class Option
    {
        public const int VERSION = 1;

        public LanguageOption languageOption;
        public VideoOption videoOption;
        public AudioOption audioOption;
        public ControlOption controlOption;
    }
}
