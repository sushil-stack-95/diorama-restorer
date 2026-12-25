Shader "Hidden/DioramaRestorer/MaskBrushBlit"
{
    Properties
    {
        _MainTex ("Current MaskMap", 2D) = "black" {}
        _BrushUV ("Brush (u, v, radius, strength)", Vector) = (0.5, 0.5, 0.0625, 0.25)
        _ChannelMask ("Channel Mask (RGBA)", Vector) = (1, 0, 0, 0)
        _TargetValue ("Target Channel Value", Float) = 0
    }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _BrushUV;
            float4 _ChannelMask;
            float _TargetValue;

            // QA-006 fix: Exact linear falloff & MoveTowards blend matching MaskPainter.UpdateCpuMirror()
            float MoveTowardsChannel(float current, float target, float maxDelta)
            {
                float diff = target - current;
                return current + clamp(diff, -maxDelta, maxDelta);
            }

            fixed4 frag(v2f_img i) : SV_Target
            {
                fixed4 current = tex2D(_MainTex, i.uv);
                float dist = distance(i.uv, _BrushUV.xy);
                float radius = max(_BrushUV.z, 0.001);
                if (dist > radius) return current;

                float falloff = saturate(1.0 - (dist / radius));
                float stepVal = falloff * _BrushUV.w;

                float4 next = current;
                if (_ChannelMask.r > 0.5) next.r = MoveTowardsChannel(current.r, _TargetValue, stepVal);
                if (_ChannelMask.g > 0.5) next.g = MoveTowardsChannel(current.g, _TargetValue, stepVal);
                if (_ChannelMask.b > 0.5) next.b = MoveTowardsChannel(current.b, _TargetValue, stepVal);
                if (_ChannelMask.a > 0.5) next.a = MoveTowardsChannel(current.a, _TargetValue, stepVal);
                return next;
            }
            ENDCG
        }
    }
}
