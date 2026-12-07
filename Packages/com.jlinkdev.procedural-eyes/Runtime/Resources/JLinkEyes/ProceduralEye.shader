Shader "JLink/Procedural Eyes/Eye Surface"
{
    Properties
    {
        [HideInInspector] _Radii("Globe radii", Vector) = (0.5,0.5,0.5,0)
        [HideInInspector] _Form("Iris, curvature, species, shape", Vector) = (0.50,0.36,0,0)
        [HideInInspector] _Markings("Fibers, flecks, rim, veins", Vector) = (0.85,0.32,0.72,0.45)
        [HideInInspector] _Pupil("Minimum, maximum, glow", Vector) = (0.16,0.64,0,0)
        [HideInInspector] _Facets("Scale, highlight, pseudopupil", Vector) = (0.43,0.72,1,0)
        [HideInInspector] _HumanIris("Crypts, furrows, collarette, central pigmentation", Vector) = (0.55,0.46,0.50,0.45)
        [HideInInspector] _HumanPatternSeed("Eye landmark seeds", Vector) = (0.22,0.67,0.41,0.83)
        [HideInInspector] _HumanPatternTraits("Person iris traits", Vector) = (0.50,0.45,0.55,0.50)
        [HideInInspector] _HumanPatternMorphology("Spokes, opening size, pigment distribution, relief", Vector) = (0.5,0.5,0.5,0.5)
        [HideInInspector] _HumanPatternCached("Use baked landmarks", Float) = 0
        _IrisColor("Iris", Color) = (0.4627451,0.4666667,0.4117647,1)
        _AccentColor("Accent", Color) = (0.6235294,0.4588235,0.2392157,1)
        _ScleraColor("Sclera", Color) = (0.94,0.89,0.84,1)
        _FacetColor("Facet", Color) = (0.05,0.63,0.59,1)
        [NoScaleOffset] _StromaMap("Iris stroma", 2D) = "gray" {}
        [HideInInspector][NoScaleOffset] _HumanPatternMap("Generated human iris tissue", 2D) = "gray" {}
        [HideInInspector] _Dilation("Dilation", Float) = 0.48
        [HideInInspector] _EyeSeed("Individual", Float) = 0.317
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "DisableBatching"="True" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "EyeSurface.hlsl"

        struct Attributes { float3 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 sphere : TEXCOORD0;
            float3 positionWS : TEXCOORD1;
            UNITY_VERTEX_OUTPUT_STEREO
        };

        Varyings EyeVertex(Attributes input)
        {
            Varyings output = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            float3 pos, normal;
            EyeGeometry(input.positionOS, pos, normal);
            output.sphere = input.positionOS;
            output.positionWS = TransformObjectToWorld(pos);
            output.positionCS = TransformWorldToHClip(output.positionWS);
            return output;
        }
        ENDHLSL

        Pass
        {
            Name "EyeForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex EyeVertex
            #pragma fragment EyeFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #if UNITY_VERSION >= 600010
                #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #else
                #pragma multi_compile _ _FORWARD_PLUS
            #endif
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float3 EyeLighting(Light light, float3 diffuse, float3 normal, float3 coat,
                               float3 view, float compound)
            {
                float ndl = dot(normal, light.direction);
                float hemisphere = saturate(0.5 + 0.5 * ndl);
                float wrap = hemisphere * hemisphere * (0.87 + 0.13 * hemisphere);
                float3 reflection = reflect(-view, coat);
                float3 up = abs(light.direction.y) > 0.95 ? float3(1,0,0) : float3(0,1,0);
                float3 right = normalize(cross(up, light.direction));
                float3 top = cross(light.direction, right);
                float facing = dot(reflection, light.direction);
                float2 spot = float2(dot(reflection, right), dot(reflection, top)) / max(0.45, facing);
                spot = float2(0.94 * spot.x + 0.34 * spot.y, -0.34 * spot.x + 0.94 * spot.y);
                // A split softbox wraps over the wet outer surface. Its sharp central diffuser
                // and broad neighboring strip remain separate from the recessed iris shading.
                float2 box = abs(spot - float2(-0.043, 0.026)) - float2(0.083, 0.135);
                float outer = length(max(box, 0)) + min(max(box.x, box.y), 0);
                float2 stripBox = abs(spot - float2(0.143, 0.024)) - float2(0.031, 0.124);
                float strip = length(max(stripBox, 0)) + min(max(stripBox.x, stripBox.y), 0);
                float softFalloff = 0.58 + 0.38 * smoothstep(-0.15, 0.12, spot.y - spot.x * 0.53);
                float panel = ((1 - smoothstep(-0.054, 0.055, outer)) * softFalloff
                             + (1 - smoothstep(-0.028, 0.036, strip)) * 0.48) * smoothstep(0.45, 0.75, facing);
                float specDot = saturate(dot(coat, SafeNormalize(light.direction + view)));
                float gloss = pow(specDot, lerp(52, 44, compound)) * 0.10 + panel * lerp(0.69, 0.78, compound);
                float edge = pow(1 - saturate(dot(coat, view)), 3) * smoothstep(-0.12, 0.68, dot(coat, light.direction));
                gloss += edge * 0.16;
                gloss *= smoothstep(-0.1, 0.15, dot(coat, light.direction));
                float scatter = lerp(0.18, 0.02, compound);
                float diffuseVisibility = lerp(scatter, 1, light.shadowAttenuation);
                return (diffuse * wrap * 0.74 * diffuseVisibility + gloss * light.shadowAttenuation) * light.color * light.distanceAttenuation;
            }

            half4 EyeFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 sphere = normalize(input.sphere);
                float3 pos, normalOS;
                EyeGeometry(sphere, pos, normalOS);
                float3 coat = TransformObjectToWorldNormal(normalOS);
                float3 normal = coat;
                float3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float3 viewOS = normalize(TransformWorldToObjectDir(view, false) / _Radii.xyz);
                float3 albedo, glow = 0;
                float compound = abs(_Form.z - 3) < 0.5 ? 1 : 0;
                if (compound > 0.5)
                {
                    float3 facet;
                    Compound(sphere, view, albedo, facet);
                    coat = TransformObjectToWorldNormal(normalize(facet / _Radii.xyz));
                }
                else
                {
                    float turn = atan2(sphere.y, sphere.x + 1e-7) / TWO_PI;
                    albedo = Sclera(sphere, turn);
                    if (sphere.z > 0)
                    {
                        bool human = _Form.z < 0.5;
                        float2 uv, tissueRay = 0;
                        if (human) uv = HumanCorneaUV(sphere, pos, normalOS, viewOS, tissueRay);
                        else uv = RefractedIrisUV(sphere, pos, normalOS, viewOS);
                        float r = length(sphere.xy) / _Form.x;
                        float transition = max(0.039, min(0.10, fwidth(r)));
                        float cover = 1 - smoothstep(1 - transition, 1 + transition, r);
                        if (human) cover *= 1 - smoothstep(0.988, 1.044, length(uv));
                        float rimShadow = exp(-abs(r - 1.0) * 18) * _Markings.z;
                        albedo *= 1 - 0.29 * rimShadow;
                        if (cover > 0)
                        {
                            float relief;
                            float3 iris;
                            if (human) iris = HumanIris(uv, tissueRay, glow, relief);
                            else iris = Iris(uv, glow, relief);
                            iris *= 1 - rimShadow * 0.33;
                            albedo = lerp(albedo, iris, cover);
                            glow *= cover;
                            float2 slope = IrisSlope(uv, relief);
                            float3 irisNormal = TransformObjectToWorldNormal(normalize(float3(uv * 0.23 - slope, 1) / _Radii.xyz));
                            normal = normalize(lerp(coat, irisNormal, cover * 0.92));
                        }
                    }
                }
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 shadowCoord = ComputeScreenPos(TransformWorldToHClip(input.positionWS));
                #else
                    float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                #endif
                float3 lit = albedo * max(SampleSH(normal), 0.028);
                lit += EyeLighting(GetMainLight(shadowCoord), albedo, normal, coat, view, compound);
                #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX)
                    #if USE_CLUSTER_LIGHT_LOOP || USE_FORWARD_PLUS
                        [loop] for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); ++lightIndex)
                        {
                            #if USE_CLUSTER_LIGHT_LOOP
                                CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
                            #else
                                FORWARD_PLUS_SUBTRACTIVE_LIGHT_CHECK
                            #endif
                            lit += EyeLighting(GetAdditionalLight(lightIndex, input.positionWS, half4(1,1,1,1)), albedo, normal, coat, view, compound);
                        }
                    #endif
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        lit += EyeLighting(GetAdditionalLight(lightIndex, input.positionWS, half4(1,1,1,1)), albedo, normal, coat, view, compound);
                    LIGHT_LOOP_END
                #endif
                float fresnel = 0.026 + 0.32 * pow(1 - saturate(dot(coat, view)), 4);
                lit += fresnel * GlossyEnvironmentReflection(reflect(-view, coat), input.positionWS, 0.24h, 1.0h, inputData.normalizedScreenSpaceUV);
                float fog = ComputeFogFactor(TransformWorldToHClip(input.positionWS).z);
                return half4(MixFog(lit + glow, fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex EyeVertex
            #pragma fragment DepthFragment
            half4 DepthFragment(Varyings input) : SV_Target { return input.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;
            float4 ShadowVertex(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 pos, normal;
                EyeGeometry(input.positionOS, pos, normal);
                float3 ws = TransformObjectToWorld(pos);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 light = normalize(_LightPosition - ws);
                #else
                    float3 light = _LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, TransformObjectToWorldNormal(normal), light)));
            }
            half4 ShadowFragment() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
