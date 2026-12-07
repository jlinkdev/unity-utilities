Shader "JLink/Procedural Eyes/EditableSamples/Studio backdrop"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Varyings { float4 clip : SV_POSITION; float4 projected : TEXCOORD0; };
            Varyings vert(float4 position : POSITION)
            {
                Varyings o;
                o.clip = UnityObjectToClipPos(position);
                o.projected = ComputeScreenPos(o.clip);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.projected.xy / i.projected.w;
                float2 offset = (uv - float2(.49, .52)) * float2(1.24, 1.0);
                float glow = exp2(-4.8 * dot(offset, offset));
                float3 color = lerp(float3(.066, .088, .116), float3(.166, .204, .253), glow);
                #ifndef UNITY_COLORSPACE_GAMMA
                    color = GammaToLinearSpace(color);
                #endif
                return half4(color, 1);
            }
            ENDCG
        }
    }
}
