Shader "JLink/Procedural Eyes/EditableSamples/Target bead"
{
    Properties { _Brightness ("Brightness", Range(0,1)) = 0.65 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Varyings { float4 position : SV_POSITION; float2 disk : TEXCOORD0; };
            float _Brightness;
            Varyings vert(float4 vertex : POSITION) {
                Varyings o;
                float3 center = UnityObjectToViewPos(float3(0,0,0));
                float diameter = length(unity_ObjectToWorld._m00_m10_m20);
                center.xy += vertex.xy * diameter;
                o.position = mul(UNITY_MATRIX_P, float4(center, 1));
                o.disk = vertex.xy * 6.0;
                return o;
            }
            float4 frag(Varyings i) : SV_Target {
                float2 p = i.disk;
                float r = length(p);
                float aa = max(fwidth(r), .008);
                float body = 1 - smoothstep(1-aa, 1+aa, r);
                float glow = exp2(-3.9 * max(0, r-1)) * (1-smoothstep(2.5, 3, r));
                float3 n = float3(p, sqrt(saturate(1-r*r)));
                float shade = saturate(dot(n, normalize(float3(-.65,.8,.28))) * .5 + .5);
                float rim = smoothstep(.80, .97, r);
                float glint = 1-smoothstep(.07, .21, length((p-float2(-.32,.47))*float2(.86,1.2)));
                float caustic = exp2(-10 * length((p-float2(.30,-.52))*float2(1,.65)));
                float3 amber = lerp(float3(.42,.14,.018), float3(1,.69,.23), shade);
                amber = lerp(amber, float3(1,.85,.54), rim * .84);
                amber = lerp(amber, float3(1,.97,.85), saturate(glint + caustic * .85));
                float brightness = lerp(.64, 1.13, _Brightness);
                float3 color = lerp(float3(1,.48,.08), amber, body) * brightness;
                #ifndef UNITY_COLORSPACE_GAMMA
                    color = GammaToLinearSpace(color);
                #endif
                return float4(color, lerp(glow * (.17+.19*_Brightness), 1, body));
            }
            ENDCG
        }
    }
}
