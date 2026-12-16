using System;
using System.Threading;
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

        private Option current;

        // 서비스의 상태
        private Task initializationTask;
        private bool isInitialized;
        private bool isApplying;

        // 이전 적용본, 새 적용본 순서로 전달
        public event Action<Option, Option> OptionChanged;

        public OptionService(
            OptionValidator validator,
            OptionApplier applier,
            IOptionStore store)
        {
            this.validator = validator
                ?? throw new ArgumentNullException(nameof(validator));

            this.applier = applier
                ?? throw new ArgumentNullException(nameof(applier));

            this.store = store
                ?? throw new ArgumentNullException(nameof(store));
        }

        public bool IsInitialized()
        {
            return isInitialized;
        }

        public bool IsApplying()
        {
            return isApplying;
        }

        public OptionDraft CreateDraft()
        {
            if (!isInitialized)
            {
                throw new InvalidOperationException("옵션 초기화가 완료되지 않았습니다.");
            }

            return new OptionDraft(current);
        }

        public Task InitializeAsync()
        {
            if (initializationTask == null ||
                initializationTask.IsFaulted ||
                initializationTask.IsCanceled)
            {
                initializationTask = initializeInternalAsync();
            }

            return initializationTask;
        }

        public bool IsValid(Option option)
        {
            return validator.IsValid(option);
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

        private async Task initializeInternalAsync()
        {
            await waitForLocalizationAsync();

            Option loaded = loadOption();

            applyInitialOption(loaded);

            current = loaded;
            isInitialized = true;
        }

        private static async Task waitForLocalizationAsync(
            CancellationToken cancellationToken = default)
        {
            // 취소하려면 await waitForLocalizationAsync(Application.exitCancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            AsyncOperationHandle<LocalizationSettings> operation =
                LocalizationSettings.InitializationOperation;

            while (!operation.IsDone)
            {
                await Awaitable.NextFrameAsync(cancellationToken);
            }

            if (operation.Status != AsyncOperationStatus.Succeeded)
            {
                throw new InvalidOperationException(
                    "Localization 초기화에 실패했습니다.",
                    operation.OperationException);
            }
        }

        private Option loadOption()
        {
            if (store.TryLoad(out Option loaded) && loaded != null)
            {
                return loaded;
            }

            Debug.LogWarning("옵션을 불러오지 못했습니다. 옵션 기본값을 사용합니다.");

            return OptionDefaults.DefaultOption();
        }

        private void applyInitialOption(Option option)
        {
            isApplying = true;

            try
            {
                OptionApplyResult result = applier.Apply(option);

                if (!result.GetIsValid())
                {
                    throw new InvalidOperationException(
                        "초기 옵션 데이터가 유효하지 않습니다.");
                }

                if (!result.IsSucceeded())
                {
                    throw new InvalidOperationException(
                        $"초기 옵션 적용 실패: {result.GetFailedCategories()}");
                }
            }
            finally
            {
                isApplying = false;
            }
        }
    }
}
