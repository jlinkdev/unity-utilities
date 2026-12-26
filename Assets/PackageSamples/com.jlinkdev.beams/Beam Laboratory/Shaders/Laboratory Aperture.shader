Shader "jlinkdev/Beams/EditableSamples/Laboratory Aperture"
{
    Properties
    {
        [HDR] _Tint("Color", Color) = (1,1,1,1)
        _Lens("Emitter glass", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" }
        Pass
        {
            Blend One One
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Lens;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS);
                o.uv = uv * 2 - 1;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float r = length(i.uv);
                float edge = saturate((1-r)/max(fwidth(r),0.0001));
                float core = exp2(-3.8*r*r);
                float bevel = exp2(-36*abs(r-0.85));
                float3 lens = _Tint.rgb * (0.55 + core*1.2 + bevel*0.42) + 0.28*core*core;
                float3 spill = _Tint.rgb * exp2(-9*r*r) * saturate(1-r);
                return half4(lerp(spill, lens, _Lens) * _Tint.a * edge, 0);
            }
            ENDHLSL
        }
    }
}
