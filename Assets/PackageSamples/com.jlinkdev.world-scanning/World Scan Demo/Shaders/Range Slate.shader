Shader "jlinkdev/World Scanning/EditableSamples/Range Slate"
{
    Properties
    {
        _BaseColor ("Slate", Color) = (.26,.27,.31,1)
        _Line ("Tile joint", Color) = (.32,.33,.36,1)
        _Grain ("Slate grain", 2D) = "gray" {}
        _Cell ("Tile size (metres)", Float) = .5
        _Smoothness ("Smoothness", Range(0,1)) = .32
        _TileAngle ("Tile rotation (degrees)", Float) = 0
        _DawnHaze ("Sunward air", Color) = (.94,.70,.58,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _Line, _DawnHaze;
            float _Cell, _TileAngle;
            half _Smoothness;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_Grain); SAMPLER(sampler_Grain);

            struct Attributes
            {
                float3 position : POSITION;
                float3 normal : NORMAL;
            };
            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half3 vertexLight : TEXCOORD2;
                float3 metres : TEXCOORD3;
                half3 normalOS : TEXCOORD4;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.world = TransformObjectToWorld(input.position);
                output.clip = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.vertexLight = VertexLighting(output.world, output.normal);
                // Use the object's axes and their lengths so rotated, scaled slabs keep square tiles.
                float3 metresPerUnit = float3(
                    length(TransformObjectToWorldDir(float3(1, 0, 0), false)),
                    length(TransformObjectToWorldDir(float3(0, 1, 0), false)),
                    length(TransformObjectToWorldDir(float3(0, 0, 1), false)));
                output.metres = input.position * metresPerUnit;
                output.normalOS = input.normal;
                return output;
            }

            // Integrate the joint over its screen footprint. Subpixel tiles disappear into the haze.
            half Joint(float2 tiles)
            {
                float2 footprint = max(fwidth(tiles), .0001);
                float2 fromEdge = abs(frac(tiles + .5) - .5);
                float halfJoint = .004 / max(.01, _Cell);
                float2 start = max(-halfJoint, fromEdge - .5 * footprint);
                float2 end = min(halfJoint, fromEdge + .5 * footprint);
                float2 inside = saturate((end - start) / footprint) * (1 - smoothstep(.18, .65, footprint));
                return max(inside.x, inside.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normal);
                half3 axes = abs(input.normalOS);
                float2 uv = axes.y >= max(axes.x, axes.z) ? input.metres.xz :
                    (axes.x > axes.z ? input.metres.zy : input.metres.xy);
                float angle = radians(_TileAngle);
                uv = mul(float2x2(cos(angle), -sin(angle), sin(angle), cos(angle)), uv);
                half joint = Joint(uv / max(.01, _Cell));
                half grain = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, uv * .58).r;

                // The shallow cut-grain relief catches the low sun on the foreground tiles.
                float height = grain * .0009;
                float3 deltaX = ddx(input.world), deltaY = ddy(input.world);
                float3 tangentX = cross(deltaY, normal), tangentY = cross(normal, deltaX);
                float determinant = dot(deltaX, tangentX);
                float3 slope = ddx(height) * tangentX + ddy(height) * tangentY;
                normal = normalize(normal - slope * sign(determinant) / max(abs(determinant), .000001));

                SurfaceData slate = (SurfaceData)0;
                slate.albedo = lerp(_BaseColor.rgb, _Line.rgb, joint) * lerp(.87, 1.13, grain);
                slate.smoothness = saturate(_Smoothness + (grain - .5) * .22 - joint * .07);
                slate.occlusion = 1;
                slate.alpha = 1;

                InputData lighting = (InputData)0;
                lighting.positionWS = input.world;
                lighting.normalWS = normal;
                lighting.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.world);
                lighting.shadowCoord = TransformWorldToShadowCoord(input.world);
                lighting.bakedGI = SampleSH(normal);
                lighting.vertexLighting = input.vertexLight;
                lighting.shadowMask = 1;
                lighting.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.clip);
                half4 color = UniversalFragmentPBR(lighting, slate);
                half fog = InitializeInputDataFog(float4(input.world, 1), 0);
                half3 fogged = MixFog(color.rgb, fog);
                float3 viewRay = input.world - _WorldSpaceCameraPos;
                float sunward = dot(normalize(viewRay.xz + .00001), normalize(GetMainLight().direction.xz));
                float distantAir = 1 - exp(-max(0, length(viewRay) - 28) * .017);
                float scattering = smoothstep(.66, .96, sunward) * distantAir;
                return half4(lerp(fogged, _DawnHaze.rgb, .51 * scattering), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormalsOnly" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthNormalsPass.hlsl"
            ENDHLSL
        }
    }
    Fallback Off
}
