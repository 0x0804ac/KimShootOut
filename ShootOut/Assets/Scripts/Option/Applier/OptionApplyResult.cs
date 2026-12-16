namespace ShootOut.Option
{
    public readonly struct OptionApplyResult
    {
        private readonly bool isValid;
        private readonly EOptionCategory failedCategories;
        private readonly EOptionCategory changedCategories;

        public readonly bool GetIsValid()
        {
            return isValid;
        }
        
        public readonly EOptionCategory GetFailedCategories()
        {
            return failedCategories;
        }
        
        public readonly EOptionCategory GetChangedCategories()
        {
            return changedCategories;
        }

        public readonly bool IsSucceeded()
        {
            return isValid && failedCategories == EOptionCategory.None;
        }

        public readonly bool IsChanged()
        {
            return changedCategories != EOptionCategory.None;
        }

        private OptionApplyResult(
            bool isValid,
            EOptionCategory failedCategories,
            EOptionCategory changedCategories)
        {
            this.isValid = isValid;
            this.failedCategories = failedCategories;
            this.changedCategories = changedCategories;
        }

        public static OptionApplyResult Invalid()
        {
            return new OptionApplyResult(
                false,
                EOptionCategory.None,
                EOptionCategory.None);
        }

        public static OptionApplyResult Applied(
            EOptionCategory failedCategories,
            EOptionCategory changedCategories)
        {
            return new OptionApplyResult(
                true,
                failedCategories,
                changedCategories);
        }

        public bool HasFailed(EOptionCategory category)
        {
            return (failedCategories & category) != 0;
        }

        public bool HasChanged(EOptionCategory category)
        {
            return (changedCategories & category) != 0;
        }
    }
}
