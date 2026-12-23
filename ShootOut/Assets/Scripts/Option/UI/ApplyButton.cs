using UnityEngine;

namespace ShootOut.Option
{
    public sealed class ApplyButton : OptionButton
    {
        protected override string GetButtonName()
        {
            return "apply-button";
        }

        protected override void execute(OptionService service, OptionDraft draft)
        {
            if (!service.TryApplyDraft(draft, out bool changed))
            {
                Debug.LogWarning("옵션을 적용하지 못했습니다.", this);
                return;
            }

            if (changed && !service.TrySave())
            {
                Debug.LogWarning("옵션을 적용했지만 저장하지 못했습니다.", this);
            }
        }
    }
}
