namespace ShootOut.Option
{
    public sealed class CancelButton : OptionButton
    {
        private const string CANCEL_BUTTON = "cancel-button";

        protected override string GetButtonName()
        {
            return CANCEL_BUTTON;
        }

        protected override void execute(
            OptionService service,
            OptionDraft draft)
        {
            service.CancelDraft(draft);
        }
    }
}
