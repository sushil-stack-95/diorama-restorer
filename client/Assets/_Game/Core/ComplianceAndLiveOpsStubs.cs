using System;
using System.Threading.Tasks;
using UnityEngine;

namespace DioramaRestorer.Core
{
    /// <summary>
    /// Integration contracts & offline-safe stubs for SDD v1.1 §1.1, §2.1, §5.2 modules:
    /// ShelfSelect, Tutorial, Addressables bundle prefetch, Google UMP consent, and Play Integrity.
    /// </summary>
    public sealed class TutorialController : MonoBehaviour
    {
        public enum Step { OrbitPrompt, ScrubDustPrompt, SnapPartPrompt, Complete }
        public Step CurrentStep { get; private set; } = Step.OrbitPrompt;
        public event Action<Step> OnStepChanged;

        public void Advance()
        {
            if (CurrentStep == Step.Complete) return;
            CurrentStep = (Step)((int)CurrentStep + 1);
            OnStepChanged?.Invoke(CurrentStep);
        }

        public void Skip()
        {
            CurrentStep = Step.Complete;
            OnStepChanged?.Invoke(CurrentStep);
        }
    }

    public sealed class AddressablesBundleLoader : MonoBehaviour
    {
        public Task<bool> PrefetchBundleAsync(string bundleKey)
        {
            // Wire to UnityEngine.AddressableAssets.Addressables.DownloadDependenciesAsync(bundleKey)
            // Starter shelf (diorama_001..003) stays in Built-In Local group so onboarding never stalls.
            Debug.Log($"[Addressables] Prefetch queued: {bundleKey}");
            return Task.FromResult(true);
        }
    }

    public sealed class UmpConsentService : MonoBehaviour
    {
        public bool CanRequestAds { get; private set; }

        public Task<bool> GatherConsentAsync()
        {
            // Wire to GoogleMobileAds.Ump.Api.ConsentInformation.Update(...) before initializing AdMob.
            CanRequestAds = true;
            return Task.FromResult(CanRequestAds);
        }
    }

    public sealed class PlayIntegrityVerifier : MonoBehaviour
    {
        public Task<string> RequestAttestationTokenAsync(string nonce)
        {
            // Wire to Google.Play.Integrity.IntegrityManager.RequestIntegrityToken(...) for IAP/reward calls.
            return Task.FromResult(string.IsNullOrEmpty(nonce) ? string.Empty : $"dev_integrity_{nonce}");
        }
    }
}
