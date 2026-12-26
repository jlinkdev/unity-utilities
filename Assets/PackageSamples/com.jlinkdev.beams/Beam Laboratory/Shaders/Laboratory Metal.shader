Shader "jlinkdev/Beams/EditableSamples/Brushed Laboratory Metal"
{
    Properties
    {
        _Grain ("Linear brushed metal grain", 2D) = "gray" {}
        _Reflectance ("Metal reflectance", Range(.02,1)) = .87
        _Smoothness ("Polish", Range(0,1)) = .65
        _Warmth ("Warm side reflection", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Name "Brushed metal"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_Grain);
            SAMPLER(sampler_Grain);
            CBUFFER_START(UnityPerMaterial)
                float4 _Grain_ST;
                float _Reflectance, _Smoothness, _Warmth;
            CBUFFER_END
            struct Attributes { float3 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };
            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.world = TransformObjectToWorld(i.positionOS);
                o.normal = TransformObjectToWorldNormal(i.normalOS);
                o.uv = TRANSFORM_TEX(i.uv, _Grain);
                o.clip = TransformWorldToHClip(o.world);
                return o;
            }
            // Broad photographic cards stay resolved on the curved shell and on the very thin receiver bevel.
            float Softbox(float3 r, float3 direction, float3 longAxis, float2 spread)
            {
                float3 center = normalize(direction);
                float3 v = normalize(cross(center, longAxis));
                float3 u = cross(v, center);
                float2 p = float2(dot(r,u), dot(r,v)) / spread;
                return smoothstep(.15, .75, dot(r,center)) * exp2(-1.7 * dot(p,p));
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float grain = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, i.uv * float2(1.27, 2.7)).r - .5;
                float patina = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, i.uv * float2(3.2, .85) + .32).r - .5;
                float polish = saturate(_Smoothness + grain * .18 + patina * .075);
                float3 n = normalize(i.normal);
                float3 v = GetWorldSpaceNormalizeViewDir(i.world);
                float3 r = reflect(-v, n);
                float fresnel = pow(1 - saturate(dot(n,v)), 4);
                float rough = 1 - polish + .11 * _Warmth;
                float3 studio = (.010 + .024 * smoothstep(.22, .85, r.y)) * float3(.96,.98,1.04);
                float floorCard = Softbox(r, float3(.64,-.79,-.07), float3(.45,.18,.87), float2(.99,.43));
                float lowerEdge = Softbox(r, float3(-.57,-.83,-.10), float3(.35,.15,.92), float2(.75,.34));
                studio += .048 * floorCard + .027 * lowerEdge + .004 * _Warmth;
                float overhead = Softbox(r, float3(.18,.98,.09), float3(.88,.08,-.44),
                                         float2(.50,.18) + rough * float2(.27,.27));
                float edge = Softbox(r, float3(-.98,.17,.025), float3(.02,.60,.82),
                                     float2(.41,.15) + rough * .22);
                float bounce = Softbox(r, float3(-.53,.46,-.71), float3(.84,.44,-.32), float2(.71,.33));
                studio += overhead * float3(1.05,1.025,1.01);
                studio += edge * lerp(float3(.15,.16,.17), float3(.95,.63,.42), _Warmth);
                studio += bounce * float3(.060,.063,.068);
                float reflectance = lerp(_Reflectance, .87, fresnel * .74);
                float3 color = studio * reflectance * (1 + grain * .34 + patina * .13);
                // The polished shoulders of the absorber catch the thin edge of the overhead strip.
                float3 localN = TransformWorldToObjectNormal(n);
                float topShoulder = smoothstep(.16,.37,localN.y) * (1 - smoothstep(.62,.92,localN.y));
                float sideShoulder = smoothstep(.12,.36,abs(localN.x)) * (1 - smoothstep(.62,.91,abs(localN.x)));
                float facePolish = (1 - saturate(_Warmth * 4)) * saturate(-localN.z);
                Light key = GetMainLight();
                color += key.color * (.007 + .006 * _Reflectance) * saturate(dot(n,key.direction));
                // The broad front face reflects a grazing pool of light from the upper-left of the chamber.
                float face = smoothstep(.97, .997, -localN.z) * (1 - smoothstep(.10, .24, _Warmth));
                float wash = .29 + .54 * pow(saturate(i.uv.x), 1.35) * (.54 + .46 * i.uv.y * i.uv.y);
                color *= lerp(float3(1,1,1), wash * float3(.90,1.05,1.16), face);
                color += facePolish * (.40 * topShoulder + .045 * sideShoulder) * float3(.94,.96,1.0);
                InputData inputData = (InputData)0;
                inputData.positionWS = i.world;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.clip);
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, i.world);
                    float diffuse = saturate(dot(n,l.direction));
                    float spec = pow(saturate(dot(n, normalize(l.direction + v))), lerp(14, 70, polish));
                    color += l.color * l.distanceAttenuation * (.035 * diffuse + .09 * spec);
                LIGHT_LOOP_END
                #if defined(UNITY_COLORSPACE_GAMMA)
                    color = LinearToSRGB(color);
                #endif
                return half4(color, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Unlit/DepthOnly"
        UsePass "Universal Render Pipeline/Unlit/DepthNormalsOnly"
    }
}
