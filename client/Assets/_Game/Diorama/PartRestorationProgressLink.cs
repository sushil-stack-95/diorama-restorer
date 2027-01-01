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

        private void OnEnable()
        {
            if (maskPainter == null || partController == null)
            {
                Debug.LogWarning($"{nameof(PartRestorationProgressLink)} on '{name}' needs both references.", this);
                return;
            }
            maskPainter.OnStageProgressChanged += HandleStageProgressChanged;
            partController.OnManifestBound += SyncCurrentProgress;
            SyncCurrentProgress();
        }

        private void OnDisable()
        {
            if (maskPainter != null) maskPainter.OnStageProgressChanged -= HandleStageProgressChanged;
            if (partController != null) partController.OnManifestBound -= SyncCurrentProgress;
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