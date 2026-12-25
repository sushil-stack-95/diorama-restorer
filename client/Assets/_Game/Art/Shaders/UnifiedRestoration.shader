Shader "DioramaRestorer/UnifiedRestorationURP"
{
    Properties
    {
        _BaseMap ("Clean Base Color", 2D) = "white" {}
        _PrimerColor ("Chipped Primer Color", Color) = (0.58, 0.56, 0.52, 1)
        _DustColor ("Dust Tint", Color) = (0.76, 0.72, 0.64, 1)
        _RustColor ("Rust Tint", Color) = (0.48, 0.22, 0.10, 1)
        _MaskMap ("Dynamic MaskMap (R=Dust G=Rust B=Polish A=Paint)", 2D) = "black" {}
        _InitialMask ("Initial Dirty Mask (Before Snapshot)", Color) = (0.9, 0.7, 0.05, 0.2)
        _WipeProgress ("Before/After Wipe (Screen X: 0=Current, 1=Before)", Range(0, 1)) = 0
        _HintPulse ("Hint Pulse Intensity", Range(0, 1)) = 0
        _ColorblindHints ("Colorblind Hatch Hints", Float) = 0
        _Metallic ("Metallic", Range(0, 1)) = 0.25
        _MinSmoothness ("Dull Smoothness", Range(0, 1)) = 0.12
        _MaxSmoothness ("Polished Smoothness", Range(0, 1)) = 0.92
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float4 screenPos : TEXCOORD3;
            };

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _PrimerColor;
                half4 _DustColor;
                half4 _RustColor;
                half4 _InitialMask;
                half _WipeProgress;
                half _HintPulse;
                half _ColorblindHints;
                half _Metallic;
                half _MinSmoothness;
                half _MaxSmoothness;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionHCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.screenPos = ComputeScreenPos(OUT.positionHCS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, IN.uv);

                // QA-007 fix: Screen-space horizontal wipe curtain works cleanly across multi-island UVs.
                float2 screenUV = IN.screenPos.xy / max(IN.screenPos.w, 1e-5);
                float showBefore = step(screenUV.x, _WipeProgress);
                half dust = lerp(mask.r, _InitialMask.r, showBefore);
                half rust = lerp(mask.g, _InitialMask.g, showBefore);
                half polish = lerp(mask.b, _InitialMask.b, showBefore);
                half paint = lerp(mask.a, _InitialMask.a, showBefore);

                half3 cleanAlbedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).rgb;
                half3 paintedAlbedo = lerp(_PrimerColor.rgb, cleanAlbedo, paint);
                half3 withRust = lerp(paintedAlbedo, _RustColor.rgb, saturate(rust * 1.1));
                half3 finalAlbedo = lerp(withRust, _DustColor.rgb, saturate(dust * 0.95));

                float smoothness = lerp(_MinSmoothness, _MaxSmoothness, polish * (1.0 - max(dust, rust)));

                // Use URP PBR lighting + reflection probes so polished surfaces reflect the studio rig.
                InputData inputData = (InputData)0;
                inputData.positionWS = IN.positionWS;
                inputData.normalWS = normalize(IN.normalWS);
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(IN.positionWS);
                inputData.shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                inputData.bakedGI = SampleSH(inputData.normalWS);

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = finalAlbedo;
                surfaceData.metallic = _Metallic * (1.0 - max(dust, rust) * 0.7);
                surfaceData.smoothness = smoothness;
                surfaceData.occlusion = 1.0;
                surfaceData.alpha = 1.0;

                half4 col = UniversalFragmentPBR(inputData, surfaceData);

                // Screen-space diagonal hatch hints prevent UV seam breaks for colorblind accessibility.
                half dirtyAmount = saturate(max(max(dust, rust), 1.0 - min(polish, paint)));
                if (_HintPulse > 0.01 && dirtyAmount > 0.15)
                {
                    half hatch = _ColorblindHints > 0.5
                        ? step(0.5, frac((screenUV.x + screenUV.y) * 24.0))
                        : 1.0;
                    half glow = _HintPulse * hatch * (0.5 + 0.5 * sin(_Time.y * 6.0));
                    col.rgb = lerp(col.rgb, half3(0.2, 0.95, 0.78), glow * 0.6);
                }

                return col;
            }
            ENDHLSL
        }

        // QA-007 fix: ShadowCaster & DepthOnly passes required for URP plinth shadows and depth prepass.
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
