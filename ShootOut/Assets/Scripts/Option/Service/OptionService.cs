using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace ShootOut.Option
{
    public sealed class OptionService
    {
        // 생성자에서 전달받는 협력 객체
        private readonly OptionValidator validator;
        private readonly OptionApplier applier;
        private readonly IOptionStore store;

        // 서비스가 관리하는 상태
        private Option current;
        private bool isApplying;

        // 이전 적용본, 새 적용본 순서로 전달
        public event Action<Option, Option> OptionChanged;

        public OptionService(
            OptionValidator validator,
            OptionApplier applier,
            IOptionStore store)
        {
            this.validator = validator;
            this.applier = applier;
            this.store = store;

            // current = ?
            isApplying = false;
        }

        public OptionDraft CreateDraft()
        {
            return new OptionDraft(current);
        }

        public bool IsApplying()
        {
            return isApplying;
        }

        public async Task InitializeAsync()
        {
            var initialization = LocalizationSettings.InitializationOperation;

            while (!initialization.IsDone)
            {
                await Awaitable.NextFrameAsync(); // Localization 초기화 완료될 때까지 기다리기
            }

            if (initialization.Status != AsyncOperationStatus.Succeeded)
            {
                throw new InvalidOperationException(
                    "Localization 초기화에 실패했습니다.",
                    initialization.OperationException);
            }

            // 여기서부터 저장된 언어 옵션을 검증하고 적용할 수 있습니다.
        }

        public bool IsValid(Option option)
        {
            return validator.IsValidOption(option);
        }

        public bool IsValidLanguageOption(LanguageOption option)
        {
            return validator.IsValidLanguageOption(option);
        }

        public bool IsValidVideoOption(VideoOption option)
        {
            return validator.IsValidVideoOption(option);
        }

        public bool IsValidAudioOption(AudioOption option)
        {
            return validator.IsValidAudioOption(option);
        }

        public bool IsValidControlOption(ControlOption option)
        {
            return validator.IsValidControlOption(option);
        }

        public bool TryApply(Option option, out bool changed)
        {
            changed = false;
            if (isApplying)
            {
                return false;
            }
            // 전체 검증
            // 적용 요청
            // 현재 옵션 갱신
            // 변경 이벤트 발행
            // 결과 반환
            isApplying = false;
            throw new NotImplementedException();
        }
    }
}
