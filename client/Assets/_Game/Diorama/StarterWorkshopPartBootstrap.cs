using UnityEngine;

namespace DioramaRestorer.Diorama
{
    /// <summary>
    /// Serialized starter-scene configuration that creates and binds the runtime
    /// restoration components after the generated scene is opened.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StarterWorkshopPartBootstrap : MonoBehaviour
    {
        [SerializeField] private Material brushBlitMaterial;
        [SerializeField] private string partId;
        [SerializeField] private string displayName;
        [SerializeField] private string[] stages = { "dust", "rust", "polish", "paint" };
        [SerializeField, Range(0f, 1f)] private float initialDust = 0.85f;
        [SerializeField, Range(0f, 1f)] private float initialRust = 0.70f;
        [SerializeField, Range(0f, 1f)] private float initialPolish = 0.05f;
        [SerializeField, Range(0f, 1f)] private float initialPaint = 0.20f;
        [SerializeField, Range(0f, 1f)] private float cleanThreshold = 0.90f;

        private MaskPainter _maskPainter;
        private PartController _partController;

        public bool HasBrushMaterial => brushBlitMaterial != null;
        public bool HasValidConfiguration => !string.IsNullOrWhiteSpace(partId)
            && stages != null && stages.Length == 4
            && cleanThreshold > 0f && cleanThreshold <= 1f;

        public void Configure(Material brushMaterial, string id, string label, string[] restorationStages,
            float dust, float rust, float polish, float paint, float threshold)
        {
            brushBlitMaterial = brushMaterial;
            partId = id;
            displayName = label;
            stages = restorationStages ?? new string[0];
            initialDust = Mathf.Clamp01(dust);
            initialRust = Mathf.Clamp01(rust);
            initialPolish = Mathf.Clamp01(polish);
            initialPaint = Mathf.Clamp01(paint);
            cleanThreshold = Mathf.Clamp01(threshold);
        }

        private void Awake()
        {
            BindRuntimeComponents();
        }

        private void BindRuntimeComponents()
        {
            var targetRenderer = GetComponent<Renderer>();
            if (targetRenderer == null)
            {
                Debug.LogError("[Diorama Restorer] Starter restoration part '" + name
                    + "' has no Renderer.", this);
                return;
            }

            _maskPainter = GetComponent<MaskPainter>();
            if (_maskPainter == null) _maskPainter = gameObject.AddComponent<MaskPainter>();

            _partController = GetComponent<PartController>();
            if (_partController == null) _partController = gameObject.AddComponent<PartController>();

            var initialLevels = new InitialMaskLevels
            {
                dust = initialDust,
                rust = initialRust,
                polish = initialPolish,
                paint = initialPaint
            };

            _maskPainter.ConfigureBrushMaterial(brushBlitMaterial);
            _maskPainter.Initialize(initialLevels, targetRenderer);

            var manifest = new PartManifest
            {
                partId = string.IsNullOrWhiteSpace(partId) ? gameObject.name : partId,
                displayName = string.IsNullOrWhiteSpace(displayName) ? gameObject.name : displayName,
                socketId = string.Empty,
                material = "starter_restoration",
                stages = stages ?? new string[0],
                initialMaskLevels = initialLevels,
                cleanThreshold = cleanThreshold,
                startsDetached = false
            };
            _partController.Bind(manifest, null);

            var progressLink = GetComponent<PartRestorationProgressLink>();
            if (progressLink == null)
                progressLink = gameObject.AddComponent<PartRestorationProgressLink>();
            progressLink.Configure(_maskPainter, _partController);
        }
    }
}