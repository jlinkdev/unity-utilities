Shader "jlinkdev/Water System/EditableSamples/Brushed Aluminium"
{
    Properties
    {
        _BaseColor ("Aluminium tint", Color) = (.84,.85,.86,1)
        [NoScaleOffset] _BaseMap ("Brushing (roughness in alpha)", 2D) = "gray" {}
        _Smoothness ("Smoothness", Range(.1,.9)) = .62
        _Anisotropy ("Directional brushing", Range(0,.85)) = .66
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half _Smoothness, _Anisotropy;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Name "BrushedForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/BSDF.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/ImageBasedLighting.hlsl"
            #include "CourtyardSky.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            struct Attributes
            {
                float3 position : POSITION;
                float3 normal : NORMAL;
                float4 tangent : TANGENT;
                float2 uv : TEXCOORD0;
            };
            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half3 tangent : TEXCOORD2;
                float2 uv : TEXCOORD3;
                half fog : TEXCOORD4;
            };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.world = TransformObjectToWorld(input.position);
                output.clip = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.tangent = TransformObjectToWorldDir(input.tangent.xyz);
                output.uv = input.uv;
                output.fog = ComputeFogFactor(output.clip.z);
                return output;
            }

            half3 DirectBrushedLight(Light light, BRDFData material, float3 n, float3 t, float3 b,
                float3 view, real roughnessT, real roughnessB)
            {
                float nDotL = saturate(dot(n, light.direction));
                float3 h = SafeNormalize(view + light.direction);
                float dv = DV_SmithJointGGXAniso(dot(t,h), dot(b,h), saturate(dot(n,h)),
                    dot(t,view), dot(b,view), max(.001, dot(n,view)),
                    dot(t,light.direction), dot(b,light.direction), nDotL, roughnessT, roughnessB);
                half3 specular = dv * F_Schlick(material.specular, saturate(dot(view,h)));
                return (material.diffuse * INV_PI + specular) * light.color * (nDotL * light.distanceAttenuation * light.shadowAttenuation);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 grain = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 tint = _BaseColor.rgb * lerp(.7h, 1.09h, grain.r);
                half smoothness = saturate(_Smoothness + (grain.a - .82h) * .65h);
                half alpha = 1;
                BRDFData material;
                InitializeBRDFData(tint, .94h, 0, smoothness, alpha, material);
                float3 n = normalize(input.normal);
                float3 t = normalize(input.tangent - n * dot(input.tangent,n));
                float3 b = cross(n,t);
                float3 view = GetWorldSpaceNormalizeViewDir(input.world);

                // U follows the long machined grooves. Roughness is greater across those grooves.
                real roughnessT, roughnessB;
                ConvertAnisotropyToRoughness(material.perceptualRoughness, -_Anisotropy, roughnessT, roughnessB);
                real3 probeNormal;
                real probeRoughness;
                GetGGXAnisotropicModifiedNormalAndRoughness(b, t, n, view, -_Anisotropy, material.perceptualRoughness,
                    probeNormal, probeRoughness);
                InputData inputData = (InputData)0;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.clip);
                inputData.positionWS = input.world;
                AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(inputData.normalizedScreenSpaceUV);
                half3 reflected = GlossyEnvironmentReflection(reflect(-view,probeNormal), input.world,
                    probeRoughness, 1, inputData.normalizedScreenSpaceUV);
                // The pool's probe sits below the roof. Upward rays from these exposed fins see
                // open sky where the same ray from that probe still hits a courtyard wall.
                float3 skyRay = reflect(-view,n);
                half skyWeight = .82h * smoothstep(-.06h, .50h, skyRay.y);
                half4 skySample = SAMPLE_TEXTURECUBE_LOD(_GlossyEnvironmentCubeMap, sampler_GlossyEnvironmentCubeMap,
                    skyRay, PerceptualRoughnessToMipmapLevel(material.perceptualRoughness));
                half3 sky = DecodeHDREnvironment(skySample, _GlossyEnvironmentCubeMap_HDR);
                half3 skyIrradiance = SampleSH(normalize(n + float3(0, 1.15, 0)));
                half3 openSky = skyIrradiance * .72h + CourtyardCloudRadiance(skyRay, material.perceptualRoughness);
                reflected = lerp(reflected, max(sky, openSky), skyWeight);
                half3 indirect = EnvironmentBRDF(material, SampleSH(n), reflected, Pow4(1 - saturate(dot(n,view))));
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.world));
                float3 direct = DirectBrushedLight(sun, material, n, t, b, view, roughnessT, roughnessB);
                // The brushed finish carries a broad satin highlight underneath the narrow
                // directional streaks. Both lobes retain the sun's color and realtime shadows.
                float3 broad = DirectBrushedLight(sun, material, n, t, b, view,
                    max(roughnessT, .28h), max(roughnessB, .58h));
                direct = lerp(direct, broad, .55h);
                #if defined(_ADDITIONAL_LIGHTS)
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light light = GetAdditionalLight(lightIndex, input.world, half4(1,1,1,1));
                    direct += DirectBrushedLight(light, material, n, t, b, view, roughnessT, roughnessB);
                LIGHT_LOOP_END
                #endif
                return half4(MixFog(indirect * ao.indirectAmbientOcclusion + direct * ao.directAmbientOcclusion, input.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthNormalsPass.hlsl"
            ENDHLSL
        }
    }
    Fallback Off
}
