using System;
using System.Collections.Generic;
using System.IO;
using DioramaRestorer.Core;
using UnityEngine;

namespace DioramaRestorer.Diorama
{
    /// <summary>
    /// Pooled per-part 512x512 linear RGBA8 MaskMap painter with shared scratch RT pool,
    /// exact CPU mirror parity, and full "DR" RLE encoder + decoder (SDD v1.1 + QA-006/008 fixes).
    /// Channels: R = Dust (1->0), G = Rust (1->0), B = Polish (0->1), A = Paint Touch-Up (0->1).
    /// </summary>
    public sealed class MaskPainter : MonoBehaviour
    {
        public const int GpuResolution = 512;
        public const int MirrorResolution = 64;

        // Shared single scratch RT across all active parts to keep VRAM at ~1 MB/part.
        private static RenderTexture _sharedScratchRT;
        private static int _activeInstances;

        [SerializeField] private Material brushBlitMaterial;
        [SerializeField] private float brushRadiusUV = 0.0625f; // exactly 4 / 64 mirror pixels

        private RenderTexture _maskRT;
        private Color32[] _mirrorGrid;
        private InitialMaskLevels _initialLevels = new();

        public RenderTexture ActiveMaskTexture => _maskRT;

        public void ConfigureBrushMaterial(Material material)
        {
            brushBlitMaterial = material;
        }
        public event Action<float> OnProgressChanged;
        public event Action<string, float> OnStageProgressChanged;

        private static RenderTexture EnsureSharedScratch()
        {
            if (_sharedScratchRT == null)
            {
                _sharedScratchRT = new RenderTexture(
                    GpuResolution, GpuResolution, 0,
                    RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                _sharedScratchRT.Create();
            }
            return _sharedScratchRT;
        }

        private void Awake()
        {
            _activeInstances++;
        }

        public void Initialize(InitialMaskLevels initialLevels, Renderer targetRenderer)
        {
            _initialLevels = initialLevels ?? new InitialMaskLevels();

            if (_maskRT == null)
            {
                // Linear color space prevents sRGB gamma distortion of R/G/B/A mask channels.
                _maskRT = new RenderTexture(
                    GpuResolution, GpuResolution, 0,
                    RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                _maskRT.Create();
            }

            EnsureSharedScratch();

            _mirrorGrid = new Color32[MirrorResolution * MirrorResolution];
            Color32 initColor = new(
                (byte)Mathf.RoundToInt(_initialLevels.dust * 255f),
                (byte)Mathf.RoundToInt(_initialLevels.rust * 255f),
                (byte)Mathf.RoundToInt(_initialLevels.polish * 255f),
                (byte)Mathf.RoundToInt(_initialLevels.paint * 255f)
            );

            for (int i = 0; i < _mirrorGrid.Length; i++)
            {
                _mirrorGrid[i] = initColor;
            }

            UploadMirrorToGpu();

            if (targetRenderer != null)
            {
                MaterialPropertyBlock mpb = new();
                targetRenderer.GetPropertyBlock(mpb);
                mpb.SetTexture("_MaskMap", _maskRT);
                mpb.SetColor("_InitialMask", initColor);
                targetRenderer.SetPropertyBlock(mpb);
            }
        }

        public void PaintUV(Vector2 uv, RestorationTool tool, float strength, bool boosterActive)
        {
            if (_maskRT == null || tool == RestorationTool.OrbitLock || tool == RestorationTool.PuzzleTool)
                return;

            float radiusScale = boosterActive ? 1.8f : 1.0f;
            float effectiveRadiusUV = brushRadiusUV * radiusScale;
            float effectiveStrength = Mathf.Clamp01(strength * (boosterActive ? 1.75f : 1.0f));

            Vector4 channelMask = tool switch
            {
                RestorationTool.SoftBrush => new Vector4(1, 0, 0, 0),
                RestorationTool.RustScraper => new Vector4(0, 1, 0, 0),
                RestorationTool.SpongePolish => new Vector4(0, 0, 1, 0),
                RestorationTool.PaintTouchUp => new Vector4(0, 0, 0, 1),
                _ => Vector4.zero
            };

            float targetValue = (tool == RestorationTool.SpongePolish || tool == RestorationTool.PaintTouchUp) ? 1f : 0f;

            if (brushBlitMaterial != null)
            {
                RenderTexture scratch = EnsureSharedScratch();
                brushBlitMaterial.SetVector("_BrushUV", new Vector4(uv.x, uv.y, effectiveRadiusUV, effectiveStrength));
                brushBlitMaterial.SetVector("_ChannelMask", channelMask);
                brushBlitMaterial.SetFloat("_TargetValue", targetValue);
                Graphics.Blit(_maskRT, scratch, brushBlitMaterial);
                Graphics.Blit(scratch, _maskRT);
            }

            UpdateCpuMirror(uv, tool, effectiveStrength, targetValue, effectiveRadiusUV);

            // Publish the affected stage immediately so restoration-gated assembly
            // observes live brush progress instead of waiting for an external poll.
            string stage = tool switch
            {
                RestorationTool.SoftBrush => "dust",
                RestorationTool.RustScraper => "rust",
                RestorationTool.SpongePolish => "polish",
                RestorationTool.PaintTouchUp => "paint",
                _ => null
            };
            if (stage != null) ComputeStageCompletion(stage);
        }

        private void UpdateCpuMirror(Vector2 uv, RestorationTool tool, float strength, float targetValue, float radiusUV)
        {
            float rGrid = radiusUV * (MirrorResolution - 1);
            int rInt = Mathf.CeilToInt(rGrid);
            float fx = uv.x * (MirrorResolution - 1);
            float fy = uv.y * (MirrorResolution - 1);
            int cx = Mathf.Clamp(Mathf.RoundToInt(fx), 0, MirrorResolution - 1);
            int cy = Mathf.Clamp(Mathf.RoundToInt(fy), 0, MirrorResolution - 1);

            for (int y = Mathf.Max(0, cy - rInt); y <= Mathf.Min(MirrorResolution - 1, cy + rInt); y++)
            {
                for (int x = Mathf.Max(0, cx - rInt); x <= Mathf.Min(MirrorResolution - 1, cx + rInt); x++)
                {
                    float distUV = Vector2.Distance(
                        new Vector2(x / (float)(MirrorResolution - 1), y / (float)(MirrorResolution - 1)),
                        uv);
                    if (distUV > radiusUV) continue;

                    float falloff = Mathf.Clamp01(1f - distUV / Mathf.Max(radiusUV, 0.001f));
                    float step = strength * falloff;
                    int idx = y * MirrorResolution + x;
                    Color32 c = _mirrorGrid[idx];

                    switch (tool)
                    {
                        case RestorationTool.SoftBrush:
                            c.r = (byte)Mathf.RoundToInt(Mathf.MoveTowards(c.r / 255f, targetValue, step) * 255f);
                            break;
                        case RestorationTool.RustScraper:
                            c.g = (byte)Mathf.RoundToInt(Mathf.MoveTowards(c.g / 255f, targetValue, step) * 255f);
                            break;
                        case RestorationTool.SpongePolish:
                            c.b = (byte)Mathf.RoundToInt(Mathf.MoveTowards(c.b / 255f, targetValue, step) * 255f);
                            break;
                        case RestorationTool.PaintTouchUp:
                            c.a = (byte)Mathf.RoundToInt(Mathf.MoveTowards(c.a / 255f, targetValue, step) * 255f);
                            break;
                    }

                    _mirrorGrid[idx] = c;
                }
            }
        }

        public float ComputeStageCompletion(string stage)
        {
            if (_mirrorGrid == null || _mirrorGrid.Length == 0) return 0f;
            float sum = 0f;

            for (int i = 0; i < _mirrorGrid.Length; i++)
            {
                Color32 c = _mirrorGrid[i];
                sum += stage switch
                {
                    "dust" => 1f - (c.r / 255f),
                    "rust" => 1f - (c.g / 255f),
                    "polish" => c.b / 255f,
                    "paint" => c.a / 255f,
                    _ => 1f
                };
            }

            float pct = sum / _mirrorGrid.Length;
            OnProgressChanged?.Invoke(pct);
            OnStageProgressChanged?.Invoke(stage, pct);
            return pct;
        }

        public MaskDeltaData EncodeRleDelta(byte channelMask = 15)
        {
            using MemoryStream ms = new();
            using BinaryWriter bw = new(ms);

            bw.Write((byte)'D');
            bw.Write((byte)'R');
            bw.Write((byte)1);
            bw.Write((ushort)MirrorResolution);
            bw.Write((ushort)MirrorResolution);
            bw.Write(channelMask);

            List<byte> stream = new(_mirrorGrid.Length * 4);
            for (int i = 0; i < _mirrorGrid.Length; i++)
            {
                Color32 c = _mirrorGrid[i];
                if ((channelMask & 1) != 0) stream.Add(c.r);
                if ((channelMask & 2) != 0) stream.Add(c.g);
                if ((channelMask & 4) != 0) stream.Add(c.b);
                if ((channelMask & 8) != 0) stream.Add(c.a);
            }

            int pos = 0;
            while (pos < stream.Count)
            {
                byte val = stream[pos];
                ushort run = 1;
                while (pos + run < stream.Count && stream[pos + run] == val && run < ushort.MaxValue)
                {
                    run++;
                }
                bw.Write(run);
                bw.Write(val);
                pos += run;
            }

            return new MaskDeltaData
            {
                width = MirrorResolution,
                height = MirrorResolution,
                channelMask = channelMask,
                rleBase64 = Convert.ToBase64String(ms.ToArray())
            };
        }

        /// <summary>
        /// QA-008 fix: Restores CPU mirror and GPU RenderTexture from a saved "DR" RLE delta.
        /// </summary>
        public bool DecodeRleDelta(MaskDeltaData delta)
        {
            if (delta == null || string.IsNullOrEmpty(delta.rleBase64) || _mirrorGrid == null)
                return false;

            byte[] raw;
            try
            {
                raw = Convert.FromBase64String(delta.rleBase64);
            }
            catch
            {
                return false;
            }

            if (raw.Length < 8 || raw[0] != 'D' || raw[1] != 'R' || raw[2] != 1)
                return false;

            using MemoryStream ms = new(raw);
            using BinaryReader br = new(ms);
            br.ReadBytes(3);
            int w = br.ReadUInt16();
            int h = br.ReadUInt16();
            byte cm = br.ReadByte();
            if (w != MirrorResolution || h != MirrorResolution) return false;

            int channels = ((cm & 1) != 0 ? 1 : 0) + ((cm & 2) != 0 ? 1 : 0) +
                           ((cm & 4) != 0 ? 1 : 0) + ((cm & 8) != 0 ? 1 : 0);
            int expected = w * h * channels;
            List<byte> values = new(expected);

            while (ms.Position + 3 <= ms.Length && values.Count < expected)
            {
                ushort run = br.ReadUInt16();
                byte val = br.ReadByte();
                for (int i = 0; i < run && values.Count < expected; i++) values.Add(val);
            }

            if (values.Count != expected) return false;

            int k = 0;
            for (int i = 0; i < _mirrorGrid.Length; i++)
            {
                Color32 c = _mirrorGrid[i];
                if ((cm & 1) != 0) c.r = values[k++];
                if ((cm & 2) != 0) c.g = values[k++];
                if ((cm & 4) != 0) c.b = values[k++];
                if ((cm & 8) != 0) c.a = values[k++];
                _mirrorGrid[i] = c;
            }

            UploadMirrorToGpu();
            return true;
        }

        private void UploadMirrorToGpu()
        {
            if (_maskRT == null || _mirrorGrid == null) return;
            Texture2D tmp = new(MirrorResolution, MirrorResolution, TextureFormat.RGBA32, false, true)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            tmp.SetPixels32(_mirrorGrid);
            tmp.Apply(false, false);
            Graphics.Blit(tmp, _maskRT);
            Destroy(tmp);
        }

        private void OnDestroy()
        {
            if (_maskRT != null) _maskRT.Release();
            _activeInstances = Mathf.Max(0, _activeInstances - 1);
            if (_activeInstances == 0 && _sharedScratchRT != null)
            {
                _sharedScratchRT.Release();
                _sharedScratchRT = null;
            }
        }
    }
}
