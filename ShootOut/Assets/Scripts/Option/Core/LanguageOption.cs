using System;

namespace ShootOut.Option
{
    [Serializable]
    public sealed class LanguageOption : IOption
    {
        public const string DEFAULT_LOCALE = "ko";

        public string localeCode;

        public LanguageOption(LanguageOption original)
        {
            localeCode = original.localeCode;
        }

        public LanguageOption(string localeCode = DEFAULT_LOCALE)
        {
            this.localeCode = localeCode;
        }

        internal bool ValueEquals(LanguageOption other)
        {
            return other != null &&
                localeCode == other.localeCode;
        }
    }
}
