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
        private OptionDraft preview;

        // 서비스의 상태
        private Task initializationTask;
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

        public bool IsApplying()
        {
            return isApplying;
        }

        public bool IsInitialized()
        {
            return current != null;
        }

        public Task InitializeAsync()
        {
            if (initializationTask == null ||
                initializationTask.IsFaulted ||
                initializationTask.IsCanceled)
            {
                initializationTask = initializeInternalAsync(Application.exitCancellationToken);
            }

            return initializationTask;
        }

        public Option GetCurrent()
        {
            ensureInitialized();
            return current.Copy();
        }

        public OptionDraft CreateDraft()
        {
            ensureInitialized();
            return new OptionDraft(current);
        }

        public bool HasChanges(OptionDraft draft)
        {
            ensureInitialized();
            // UI에서 반복해서 비교할 때 옵션과 키 목록을 복사하지 않는다.
            return draft != null && !current.ValueEquals(
                draft.languageOption, draft.videoOption, draft.audioOption, draft.controlOption);
        }

        public bool TryPreviewLanguage(OptionDraft draft, string localeCode)
        {
            if (!canPreview(draft))
            {
                return false;
            }

            LanguageOption next = new(localeCode);
            LanguageOption previous = preview?.languageOption ?? current.languageOption;
            if (!tryApplyPreview(applier.Language, next, previous))
            {
                return false;
            }

            draft.languageOption = next;
            updatePreview(draft);
            return true;
        }

        public bool TryPreviewAudio(OptionDraft draft, int musicVolumePercent, int sfxVolumePercent)
        {
            if (!canPreview(draft))
            {
                return false;
            }

            AudioOption next = new(musicVolumePercent, sfxVolumePercent);
            AudioOption previous = preview?.audioOption ?? current.audioOption;
            if (!tryApplyPreview(applier.Audio, next, previous))
            {
                return false;
            }

            draft.audioOption = next;
            updatePreview(draft);
            return true;
        }

        // 창을 닫을 때는 해당 임시본이 미리 보여 주던 항목만 되돌린다.
        public void EndPreview(OptionDraft draft)
        {
            if (preview == null || preview != draft || !isReady())
            {
                return;
            }

            preview = null;
            if (!current.audioOption.ValueEquals(draft.audioOption) &&
                !tryApplyPreview(applier.Audio, current.audioOption))
            {
                // 복원에 실패하면 tryApplyPreview에서 전체 복구를 시도한다.
                return;
            }

            if (!current.languageOption.ValueEquals(draft.languageOption))
            {
                tryApplyPreview(applier.Language, current.languageOption);
            }
        }

        public void CancelDraft(OptionDraft draft)
        {
            ensureInitialized();
            if (draft == null)
            {
                throw new ArgumentNullException(nameof(draft));
            }

            EndPreview(draft);
            if (!isReady())
            {
                return;
            }

            // 편집 중 다른 곳에서 적용한 변경까지 반영해 최신 확정본으로 되돌린다.
            draft.AcceptApplied(current);
            draft.Cancel();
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

        public Option Repair(Option option)
        {
            // 복구 결과를 미리 확인한 뒤 사용자가 적용할 수 있도록 원본과 분리한다.
            return validator.Repair(option?.Copy());
        }

        public bool TryApplyDraft(OptionDraft draft, out bool changed)
        {
            if (!tryApplyOwned(draft?.ToOption(), out changed))
            {
                return false;
            }

            draft.AcceptApplied(current);
            return true;
        }

        public bool TryApply(Option option, out bool changed)
        {
            return tryApplyOwned(option?.Copy(), out changed);
        }

        public bool TryReload(out bool changed)
        {
            changed = false;
            if (!isReady() || !store.TryLoad(out Option loaded, current))
            {
                return false;
            }

            return TryApply(loaded, out changed);
        }

        public bool TryRestoreDefaults(out bool changed)
        {
            changed = false;
            if (!isReady())
            {
                return false;
            }

            return tryApplyOwned(OptionDefaults.DefaultOption(), out changed);
        }

        public bool TryReapplyCurrent()
        {
            return TryApply(current, out _);
        }

        public bool TrySave()
        {
            return isReady() && store.TrySave(current.Copy());
        }

        private async Task initializeInternalAsync(CancellationToken token)
        {
            await waitForRuntimeAsync(token);
            token.ThrowIfCancellationRequested();

            // TryLoad 실패 시에도 대체값이 있으므로 동일한 검증·적용 절차를 거친다.
            store.TryLoad(out Option loaded);
            applyInitialOption(loaded);
        }

        private static async Task waitForRuntimeAsync(CancellationToken token)
        {
            // 첫 장면의 시작 시점까지 기다린 뒤 믹서와 언어 설정을 사용한다.
            await Awaitable.NextFrameAsync(token);
            AsyncOperationHandle<LocalizationSettings> operation =
                LocalizationSettings.InitializationOperation;
            while (!operation.IsDone)
            {
                await Awaitable.NextFrameAsync(token);
            }

            if (operation.Status != AsyncOperationStatus.Succeeded)
            {
                throw new InvalidOperationException(
                    "Localization 초기화 실패",
                    operation.OperationException);
            }
        }

        private void applyInitialOption(Option loaded)
        {
            isApplying = true;
            try
            {
                OptionApplyResult result = applier.Apply(loaded);
                if (!result.IsSucceeded())
                {
                    throw new InvalidOperationException(
                        $"초기 옵션 적용 실패 (유효성: {result.GetIsValid()}, 실패 항목: {result.GetFailedCategories()})");
                }

                current = loaded.Copy();
            }
            finally
            {
                isApplying = false;
            }
        }

        private bool canPreview(OptionDraft draft)
        {
            return isReady() && draft != null && (preview == null || preview == draft);
        }

        private void updatePreview(OptionDraft draft)
        {
            // 한 항목만 확정값으로 되돌려도 다른 항목의 미리보기는 유지한다.
            bool matchesCurrent = current.languageOption.ValueEquals(draft.languageOption) &&
                current.audioOption.ValueEquals(draft.audioOption);
            preview = matchesCurrent ? null : draft;
        }

        private bool tryApplyPreview<T>(IOptionApplier<T> target, T next, T previous = null)
            where T : class, IOption
        {
            isApplying = true;
            try
            {
                if (target.TryApply(next, out bool changed))
                {
                    return true;
                }

                // 부분 적용은 직전 미리보기로 되돌린다. 확정본 복원 자체가 실패하면 전체 복구를 시도한다.
                if (previous == null || (changed && !target.TryApply(previous, out _)))
                {
                    restoreAfterFailure();
                }
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                restoreAfterFailure();
            }
            finally
            {
                isApplying = false;
            }

            return false;
        }

        private bool tryApplyOwned(Option candidate, out bool changed)
        {
            changed = false;
            if (!isReady() || candidate == null)
            {
                return false;
            }

            isApplying = true;
            try
            {
                if (!tryApplyRuntime(candidate))
                {
                    return false;
                }

                preview = null;
                changed = commitIfChanged(candidate);
                return true;
            }
            finally
            {
                isApplying = false;
            }
        }

        private bool commitIfChanged(Option candidate)
        {
            if (current.ValueEquals(candidate))
            {
                return false;
            }

            Option previous = current;
            current = candidate;
            notifyChanged(previous);
            return true;
        }

        private bool tryApplyRuntime(Option candidate)
        {
            try
            {
                OptionApplyResult result = applier.Apply(candidate);
                if (result.IsSucceeded())
                {
                    return true;
                }

                if (!result.IsChanged())
                {
                    return false;
                }
            }
            catch (Exception ex)
            {
                // 예외가 발생한 시점에 일부 항목이 이미 변경됐을 수 있다.
                Debug.LogException(ex);
            }

            restoreAfterFailure();
            return false;
        }

        private void restoreAfterFailure()
        {
            preview = null;
            try
            {
                if (applier.Apply(current).IsSucceeded())
                {
                    return;
                }
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }

            // 복구 실패 시 런타임과 일치하지 않는 값을 저장하지 않도록 재초기화를 요구한다.
            current = null;
            initializationTask = null;
            Debug.LogError("기존 옵션으로 복구하지 못했습니다. InitializeAsync()로 다시 초기화하세요.");
        }

        private void notifyChanged(Option previous)
        {
            if (OptionChanged == null)
            {
                return;
            }

            foreach (Action<Option, Option> handler in OptionChanged.GetInvocationList())
            {
                try
                {
                    handler(previous.Copy(), current.Copy());
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
            }
        }

        private void ensureInitialized()
        {
            if (!IsInitialized())
            {
                throw new InvalidOperationException("옵션 초기화가 필요합니다.");
            }
        }

        private bool isReady()
        {
            return IsInitialized() && !isApplying;
        }
    }
}
