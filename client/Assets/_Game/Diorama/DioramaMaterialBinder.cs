using UnityEngine;

namespace DioramaRestorer.Diorama
{
    /// <summary>
    /// Applies a mobile-friendly PBR material profile without instantiating materials.
    /// Assign one binder per material family (painted metal, chrome, rubber, leather, glass).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DioramaMaterialBinder : MonoBehaviour
    {
        public enum MaterialPreset
        {
            PaintedMetal,
            Chrome,
            Rubber,
            Leather,
            Glass,
            Wood,
            Stone
        }

        [Header("Targets")]
        [SerializeField] private Renderer[] targetRenderers = new Renderer[0];
        [SerializeField] private MaterialPreset preset = MaterialPreset.PaintedMetal;

        [Header("Optional Detail Maps")]
        [SerializeField] private Texture normalMap;
        [SerializeField] private Texture metallicGlossMap;
        [SerializeField] private Texture occlusionMap;
        [SerializeField] private Texture emissionMap;
        [SerializeField, ColorUsage(true, true)] private Color emissionColor = Color.white;

        [Header("Overrides")]
        [SerializeField] private bool useCustomValues;
        [SerializeField, Range(0f, 1f)] private float metallic = 0.65f;
        [SerializeField, Range(0f, 1f)] private float dullSmoothness = 0.2f;
        [SerializeField, Range(0f, 1f)] private float polishedSmoothness = 0.85f;
        [SerializeField, Range(0f, 2f)] private float normalStrength = 0.7f;
        [SerializeField, Range(0f, 1f)] private float occlusionStrength = 0.8f;

        private static readonly int MetallicId = Shader.PropertyToID("_Metallic");
        private static readonly int MinSmoothnessId = Shader.PropertyToID("_MinSmoothness");
        private static readonly int MaxSmoothnessId = Shader.PropertyToID("_MaxSmoothness");
        private static readonly int BumpMapId = Shader.PropertyToID("_BumpMap");
        private static readonly int BumpScaleId = Shader.PropertyToID("_BumpScale");
        private static readonly int MetallicGlossMapId = Shader.PropertyToID("_MetallicGlossMap");
        private static readonly int UseMetallicMapId = Shader.PropertyToID("_UseMetallicMap");
        private static readonly int OcclusionMapId = Shader.PropertyToID("_OcclusionMap");
        private static readonly int OcclusionStrengthId = Shader.PropertyToID("_OcclusionStrength");
        private static readonly int EmissionMapId = Shader.PropertyToID("_EmissionMap");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void OnEnable() => Apply();
#if UNITY_EDITOR
        private void OnValidate()
        {
            if (isActiveAndEnabled) Apply();
        }
#endif

        public void Apply()
        {
            GetPresetValues(out float presetMetallic, out float presetDull, out float presetPolished,
                out float presetNormal, out float presetOcclusion);

            float m = useCustomValues ? metallic : presetMetallic;
            float dull = useCustomValues ? dullSmoothness : presetDull;
            float polished = useCustomValues ? polishedSmoothness : presetPolished;
            float normal = useCustomValues ? normalStrength : presetNormal;
            float ao = useCustomValues ? occlusionStrength : presetOcclusion;

            if (targetRenderers == null) return;
            foreach (Renderer target in targetRenderers)
            {
                if (target == null) continue;

                var block = new MaterialPropertyBlock();
                target.GetPropertyBlock(block);
                block.SetFloat(MetallicId, m);
                block.SetFloat(MinSmoothnessId, dull);
                block.SetFloat(MaxSmoothnessId, polished);
                block.SetFloat(BumpScaleId, normal);
                block.SetFloat(UseMetallicMapId, metallicGlossMap != null ? 1f : 0f);
                block.SetFloat(OcclusionStrengthId, occlusionMap != null ? ao : 0f);

                if (normalMap != null) block.SetTexture(BumpMapId, normalMap);
                if (metallicGlossMap != null) block.SetTexture(MetallicGlossMapId, metallicGlossMap);
                if (occlusionMap != null) block.SetTexture(OcclusionMapId, occlusionMap);
                if (emissionMap != null)
                {
                    block.SetTexture(EmissionMapId, emissionMap);
                    block.SetColor(EmissionColorId, emissionColor);
                }

                target.SetPropertyBlock(block);
            }
        }

        private void GetPresetValues(out float m, out float dull, out float polished,
            out float normal, out float ao)
        {
            switch (preset)
            {
                case MaterialPreset.Chrome:
                    m = 0.95f; dull = 0.48f; polished = 0.98f; normal = 0.2f; ao = 0.55f;
                    break;
                case MaterialPreset.Rubber:
                    m = 0.02f; dull = 0.08f; polished = 0.28f; normal = 0.65f; ao = 0.75f;
                    break;
                case MaterialPreset.Leather:
                    m = 0.0f; dull = 0.18f; polished = 0.48f; normal = 0.9f; ao = 0.85f;
                    break;
                case MaterialPreset.Glass:
                    m = 0.08f; dull = 0.72f; polished = 0.96f; normal = 0.1f; ao = 0.35f;
                    break;
                case MaterialPreset.Wood:
                    m = 0.03f; dull = 0.2f; polished = 0.52f; normal = 0.55f; ao = 0.8f;
                    break;
                case MaterialPreset.Stone:
                    m = 0.0f; dull = 0.16f; polished = 0.42f; normal = 0.7f; ao = 0.9f;
                    break;
                default:
                    m = 0.62f; dull = 0.2f; polished = 0.84f; normal = 0.55f; ao = 0.8f;
                    break;
            }
        }
    }
}
