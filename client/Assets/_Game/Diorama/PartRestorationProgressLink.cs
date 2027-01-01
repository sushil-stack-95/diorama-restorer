using UnityEngine;

namespace DioramaRestorer.Diorama
{
    /// <summary>Connects a part's MaskPainter stage completion to its assembly gate.</summary>
    [DisallowMultipleComponent]
    public sealed class PartRestorationProgressLink : MonoBehaviour
    {
        [SerializeField] private MaskPainter maskPainter;
        [SerializeField] private PartController partController;

        private void Reset()
        {
            if (maskPainter == null) maskPainter = GetComponent<MaskPainter>();
            if (partController == null) partController = GetComponent<PartController>();
        }

        private bool _isSubscribed;

        public void Configure(MaskPainter painter, PartController controller)
        {
            Unsubscribe();
            maskPainter = painter;
            partController = controller;
            if (isActiveAndEnabled) Subscribe();
        }

        private void OnEnable() => Subscribe();

        private void Subscribe()
        {
            if (_isSubscribed || maskPainter == null || partController == null) return;
            maskPainter.OnStageProgressChanged += HandleStageProgressChanged;
            partController.OnManifestBound += SyncCurrentProgress;
            _isSubscribed = true;
            SyncCurrentProgress();
        }

        private void OnDisable() => Unsubscribe();

        private void Unsubscribe()
        {
            if (!_isSubscribed) return;
            if (maskPainter != null) maskPainter.OnStageProgressChanged -= HandleStageProgressChanged;
            if (partController != null) partController.OnManifestBound -= SyncCurrentProgress;
            _isSubscribed = false;
        }

        private void SyncCurrentProgress()
        {
            if (partController.Manifest?.stages == null) return;
            foreach (string stage in partController.Manifest.stages)
            {
                if (!string.IsNullOrWhiteSpace(stage)) maskPainter.ComputeStageCompletion(stage);
            }
        }

        private void HandleStageProgressChanged(string stage, float progress)
        {
            partController.UpdateStageProgress(stage, progress);
        }
    }
}