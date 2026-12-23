namespace ShootOut.Option
{
    public sealed class CancelButton : OptionButton
    {
        protected override string GetButtonName()
        {
            return "cancel-button";
        }

        protected override void execute(OptionService service, OptionDraft draft)
        {
            service.CancelDraft(draft);
        }
    }
}
