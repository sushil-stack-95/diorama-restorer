using System;
using System.Collections.Generic;
using UnityEngine;

namespace DioramaRestorer.Diorama
{
    public sealed class SnapSocket : MonoBehaviour
    {
        public string socketId;
        public float snapToleranceRadius = 0.45f;
        public float snapAngleThresholdDeg = 25f;
        [SerializeField] private GameObject ghostHullPreview;

        public bool IsOccupied { get; set; }

        public void ConfigureFromManifest(PartManifest manifest)
        {
            if (manifest == null) return;
            snapToleranceRadius = Mathf.Max(0.1f, manifest.snapToleranceRadius);
            snapAngleThresholdDeg = Mathf.Clamp(manifest.snapAngleThresholdDeg, 5f, 90f);
        }

        public void SetPreviewVisible(bool visible, bool blockedByDependency = false)
        {
            if (ghostHullPreview == null) return;
            ghostHullPreview.SetActive(visible);

            if (visible && ghostHullPreview.TryGetComponent<Renderer>(out var r))
            {
                MaterialPropertyBlock mpb = new();
                r.GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", blockedByDependency
                    ? new Color(1f, 0.55f, 0.1f, 0.45f)
                    : new Color(0.25f, 0.95f, 0.72f, 0.45f));
                r.SetPropertyBlock(mpb);
            }
        }

        public bool CanSnap(Transform candidate, out float angleDiffDeg)
        {
            float dist = Vector3.Distance(candidate.position, transform.position);
            angleDiffDeg = Quaternion.Angle(candidate.rotation, transform.rotation);
            // QA-010 fix: Enforce both position tolerance and orientation threshold (reject upside-down drops).
            return !IsOccupied && dist <= snapToleranceRadius && angleDiffDeg <= snapAngleThresholdDeg;
        }
    }

    public sealed class PartController : MonoBehaviour
    {
        public PartManifest Manifest { get; private set; }
        public SnapSocket TargetSocket { get; private set; }
        public bool IsSnapped { get; private set; }
        public bool IsPuzzleSolved { get; set; }

        private Vector3 _settleVelocity;
        private bool _isSettling;
        private Vector3 _targetPos;
        private Quaternion _targetRot;
        private readonly Dictionary<string, float> _stageProgress = new();

        public event Action<PartController> OnPartSnapped;
        public event Action OnManifestBound;
        public event Action<PartController, string> OnSnapBlocked;

        public void Bind(PartManifest manifest, SnapSocket socket)
        {
            Manifest = manifest;
            TargetSocket = socket;
            _stageProgress.Clear();
            IsSnapped = !manifest.startsDetached;
            IsPuzzleSolved = manifest.puzzle == null;
            if (socket != null)
            {
                socket.ConfigureFromManifest(manifest);
                if (IsSnapped) socket.IsOccupied = true;
            }
            OnManifestBound?.Invoke();
        }

        public void UpdateStageProgress(string stage, float progress)
        {
            if (string.IsNullOrWhiteSpace(stage)) return;
            _stageProgress[stage] = Mathf.Clamp01(progress);
        }

        private bool HasRequiredRestorationProgress()
        {
            if (Manifest?.stages == null || Manifest.stages.Length == 0) return true;
            float threshold = Mathf.Clamp01(Manifest.cleanThreshold);
            foreach (string stage in Manifest.stages)
            {
                if (string.IsNullOrWhiteSpace(stage)) continue;
                if (!_stageProgress.TryGetValue(stage, out float progress) || progress < threshold)
                    return false;
            }
            return true;
        }

        public bool AreDependenciesSatisfied(HashSet<string> snappedIds)
        {
            if (Manifest?.dependsOn == null) return true;
            foreach (string dep in Manifest.dependsOn)
            {
                if (!snappedIds.Contains(dep)) return false;
            }
            return true;
        }

        public bool TryDrop(HashSet<string> snappedIds)
        {
            if (IsSnapped || TargetSocket == null) return false;

            if (!AreDependenciesSatisfied(snappedIds))
            {
                TargetSocket.SetPreviewVisible(true, blockedByDependency: true);
                OnSnapBlocked?.Invoke(this, "dependency");
                return false;
            }

            if (!HasRequiredRestorationProgress())
            {
                TargetSocket.SetPreviewVisible(true, blockedByDependency: true);
                OnSnapBlocked?.Invoke(this, "restoration");
                return false;
            }

            if (!IsPuzzleSolved)
            {
                TargetSocket.SetPreviewVisible(true, blockedByDependency: true);
                OnSnapBlocked?.Invoke(this, "puzzle");
                return false;
            }

            if (!TargetSocket.CanSnap(transform, out float angleDiff))
            {
                OnSnapBlocked?.Invoke(this, angleDiff > TargetSocket.snapAngleThresholdDeg ? "angle" : "distance");
                return false;
            }

            _targetPos = TargetSocket.transform.position;
            _targetRot = TargetSocket.transform.rotation;
            _isSettling = true;
            IsSnapped = true;
            TargetSocket.IsOccupied = true;
            TargetSocket.SetPreviewVisible(false);
            OnPartSnapped?.Invoke(this);
            return true;
        }

        private void Update()
        {
            if (!_isSettling) return;

            transform.position = Vector3.SmoothDamp(transform.position, _targetPos, ref _settleVelocity, 0.08f);
            transform.rotation = Quaternion.Slerp(transform.rotation, _targetRot, Time.deltaTime * 16f);

            if (Vector3.Distance(transform.position, _targetPos) < 0.004f)
            {
                transform.SetPositionAndRotation(_targetPos, _targetRot);
                _isSettling = false;
            }
        }
    }
}
