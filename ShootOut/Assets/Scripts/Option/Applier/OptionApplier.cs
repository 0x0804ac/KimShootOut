namespace ShootOut.Option
{
    public sealed class OptionApplier
    {
        private readonly OptionValidator validator;

        private readonly LanguageOptionApplier languageOptionApplier;
        private readonly VideoOptionApplier videoOptionApplier;
        private readonly AudioOptionApplier audioOptionApplier;
        private readonly ControlOptionApplier controlOptionApplier;

        public OptionApplier(
            OptionValidator validator,
            LanguageOptionApplier languageOptionApplier,
            VideoOptionApplier videoOptionApplier,
            AudioOptionApplier audioOptionApplier,
            ControlOptionApplier controlOptionApplier)
        {
            this.validator = validator;
            this.languageOptionApplier = languageOptionApplier;
            this.videoOptionApplier = videoOptionApplier;
            this.audioOptionApplier = audioOptionApplier;
            this.controlOptionApplier = controlOptionApplier;
        }

        public OptionApplyResult Apply(Option option)
        {
            if (!validator.IsValid(option))
            {
                return OptionApplyResult.Invalid();
            }

            EOptionCategory failed = EOptionCategory.None;
            EOptionCategory changed = EOptionCategory.None;

            applyCategory(
                languageOptionApplier,
                option.languageOption,
                EOptionCategory.Language,
                ref failed,
                ref changed);

            applyCategory(
                videoOptionApplier,
                option.videoOption,
                EOptionCategory.Video,
                ref failed,
                ref changed);

            applyCategory(
                audioOptionApplier,
                option.audioOption,
                EOptionCategory.Audio,
                ref failed,
                ref changed);

            applyCategory(
                controlOptionApplier,
                option.controlOption,
                EOptionCategory.Control,
                ref failed,
                ref changed);

            return OptionApplyResult.Applied(failed, changed);
        }

        private static void applyCategory<T>(
            IOptionApplier<T> applier,
            T option,
            EOptionCategory category,
            ref EOptionCategory failed,
            ref EOptionCategory changed)
            where T : IOption
        {
            bool succeeded = applier.TryApply(
                option, out bool categoryChanged);

            if (!succeeded)
            {
                failed |= category;
            }

            if (categoryChanged)
            {
                changed |= category;
            }
        }
    }
}
