Shader "DioramaRestorer/UnifiedRestorationURP"
{
    Properties
    {
        _BaseMap ("Clean Base Color", 2D) = "white" {}
        _BaseColor ("Base Color Tint", Color) = (1, 1, 1, 1)
        [Normal] _BumpMap ("Surface Normal", 2D) = "bump" {}
        _BumpScale ("Normal Strength", Range(0, 2)) = 1
        _MetallicGlossMap ("Metallic (R) / Smoothness (A)", 2D) = "white" {}
        _UseMetallicMap ("Use Metallic Map", Float) = 0
        _PrimerColor ("Chipped Primer Color", Color) = (0.58, 0.56, 0.52, 1)
        _DustColor ("Dust Tint", Color) = (0.76, 0.72, 0.64, 1)
        _RustColor ("Rust Tint", Color) = (0.48, 0.22, 0.10, 1)
        _MaskMap ("Dynamic MaskMap (R=Dust G=Rust B=Polish A=Paint)", 2D) = "black" {}
        _InitialMask ("Initial Dirty Mask (Before Snapshot)", Color) = (0.9, 0.7, 0.05, 0.2)
        _WipeProgress ("Before/After Wipe (Screen X: 0=Current, 1=Before)", Range(0, 1)) = 0
        _HintPulse ("Hint Pulse Intensity", Range(0, 1)) = 0
        _ColorblindHints ("Colorblind Hatch Hints", Float) = 0
        _Metallic ("Fallback Metallic", Range(0, 1)) = 0.25
        _MinSmoothness ("Dull Smoothness", Range(0, 1)) = 0.12
        _MaxSmoothness ("Polished Smoothness", Range(0, 1)) = 0.92
        _OcclusionMap ("Ambient Occlusion", 2D) = "white" {}
        _OcclusionStrength ("AO Strength", Range(0, 1)) = 1
        [HDR] _EmissionColor ("Emission Tint", Color) = (0, 0, 0, 1)
        _EmissionMap ("Emission Map", 2D) = "black" {}
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 250

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float4 tangentWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
                float4 screenPos : TEXCOORD4;
                half fogFactor : TEXCOORD5;
            };

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_MetallicGlossMap); SAMPLER(sampler_MetallicGlossMap);
            TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap);
            TEXTURE2D(_OcclusionMap); SAMPLER(sampler_OcclusionMap);
            TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BumpMap_ST;
                float4 _MetallicGlossMap_ST;
                float4 _MaskMap_ST;
                float4 _OcclusionMap_ST;
                float4 _EmissionMap_ST;
                half4 _BaseColor;
                half4 _PrimerColor;
                half4 _DustColor;
                half4 _RustColor;
                half4 _InitialMask;
                half4 _EmissionColor;
                half _BumpScale;
                half _UseMetallicMap;
                half _WipeProgress;
                half _HintPulse;
                half _ColorblindHints;
                half _Metallic;
                half _MinSmoothness;
                half _MaxSmoothness;
                half _OcclusionStrength;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionHCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.tangentWS.xyz = TransformObjectToWorldDir(IN.tangentOS.xyz);
                OUT.tangentWS.w = IN.tangentOS.w * GetOddNegativeScale();
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.screenPos = ComputeScreenPos(OUT.positionHCS);
                OUT.fogFactor = ComputeFogFactor(OUT.positionHCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, IN.uv);

                // Screen-space wipe remains stable across multi-island UV layouts.
                float2 screenUV = IN.screenPos.xy / max(IN.screenPos.w, 1e-5);
                half showBefore = step(screenUV.x, _WipeProgress);
                half dust = lerp(mask.r, _InitialMask.r, showBefore);
                half rust = lerp(mask.g, _InitialMask.g, showBefore);
                half polish = lerp(mask.b, _InitialMask.b, showBefore);
                half paint = lerp(mask.a, _InitialMask.a, showBefore);

                half3 cleanAlbedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).rgb * _BaseColor.rgb;
                half3 paintedAlbedo = lerp(_PrimerColor.rgb, cleanAlbedo, paint);
                half3 withRust = lerp(paintedAlbedo, _RustColor.rgb, saturate(rust * 1.1));
                half3 finalAlbedo = lerp(withRust, _DustColor.rgb, saturate(dust * 0.95));

                half4 metallicSample = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, IN.uv);
                half metallic = lerp(_Metallic, metallicSample.r, saturate(_UseMetallicMap));
                half mapSmoothness = metallicSample.a;
                half smoothness = lerp(_MinSmoothness, _MaxSmoothness, saturate(polish * (1.0 - max(dust, rust))));
                smoothness = lerp(smoothness, mapSmoothness, saturate(_UseMetallicMap));

                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, IN.uv), _BumpScale);
                half3 normalWS = normalize(IN.normalWS);
                half3 tangentWS = normalize(IN.tangentWS.xyz);
                half3 bitangentWS = normalize(cross(normalWS, tangentWS) * IN.tangentWS.w);
                normalWS = normalize(TransformTangentToWorld(normalTS, half3x3(tangentWS, bitangentWS, normalWS)));

                half aoSample = SAMPLE_TEXTURE2D(_OcclusionMap, sampler_OcclusionMap, IN.uv).g;
                half occlusion = lerp(1.0h, aoSample, _OcclusionStrength);
                half3 emission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, IN.uv).rgb * _EmissionColor.rgb;

                InputData inputData = (InputData)0;
                inputData.positionWS = IN.positionWS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(IN.positionWS);
                inputData.shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                inputData.bakedGI = SampleSH(normalWS);
                inputData.fogCoord = IN.fogFactor;

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = finalAlbedo;
                surfaceData.metallic = metallic * (1.0 - max(dust, rust) * 0.7);
                surfaceData.smoothness = smoothness;
                surfaceData.occlusion = occlusion;
                surfaceData.emission = emission;
                surfaceData.alpha = 1.0;

                half4 col = UniversalFragmentPBR(inputData, surfaceData);
                col.rgb = MixFog(col.rgb, IN.fogFactor);

                // Screen-space hatch hints avoid UV seam breaks for colorblind accessibility.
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

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
