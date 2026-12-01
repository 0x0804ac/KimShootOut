using System;

namespace ShootOut.Option
{
    [Serializable]
    public sealed class LanguageOption
    {
        public string localeCode;

        public LanguageOption(string localeCode)
        {
            this.localeCode = localeCode;
        }
    }
}
