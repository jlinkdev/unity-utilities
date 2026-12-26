Shader "jlinkdev/Water System/Surface"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-20" "RenderType" = "Transparent" }
        Pass
        {
            Name "Water Surface"
            Tags { "LightMode" = "UniversalForward" }
            Blend One Zero
            // This pass replaces opaque scene color (Blend One Zero). Writing depth prevents farther
            // wave triangles from overwriting nearer crests. Refraction samples the earlier opaque copy;
            // subsequent transparent geometry behind this interface is intentionally depth-occluded.
            ZWrite On
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile_fragment _ _LIGHT_LAYERS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "../Shaders/WaterOptics.hlsl"
            #include "../Shaders/WaterInterface.hlsl"

            struct Attributes { float3 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float fog : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 world = float3(input.positionOS.x + _WaterOrigin.x, 0, input.positionOS.z + _WaterOrigin.z);
                world.y = WaterHeight(world.xz);
                output.positionWS = world;
                output.positionCS = TransformWorldToHClip(world);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            float TransmittedDistance(float3 surface, float3 normal, float3 view, bool sky, float3 receiver)
            {
                // The refraction lookup returns the actual opaque receiver. Measure the segment from
                // the interface to it, stopping wherever it leaves the sides or bottom of this body.
                // A sky sample has no receiver; continue the refracted ray to the volume boundary.
                float3 delta = receiver - surface;
                float distanceToOpaque = length(delta);
                float3 ray = sky ? refract(-view, normal, 1.0 / 1.333) : delta / max(distanceToOpaque, .0001);
                float path = WaterVolumeExit(surface, ray);
                if (sky) return path;
                path = min(path, distanceToOpaque);
                return WaterExitAcrossWave(surface, ray, path);
            }

            // GGX with water's normal-incidence reflectance. Broaden an unresolved ripple's
            // highlight over its pixel footprint so distant lamps break up without sparkling.
            float3 LocalWaterHighlight(Light light, float3 normal, float3 view, float roughnessSquared)
            {
                #if defined(_LIGHT_LAYERS)
                    if (!IsMatchingLightLayer(light.layerMask, GetMeshRenderingLayer())) return 0;
                #endif
                float nl = saturate(dot(normal, light.direction));
                float nv = max(.001, dot(normal, view));
                float3 h = SafeNormalize(light.direction + view);
                float nh = saturate(dot(normal, h));
                float d = nh * nh * (roughnessSquared - 1) + 1;
                float distribution = roughnessSquared / max(1e-6, PI * d * d);
                float visibility = .5 / max(.001, nl * sqrt(nv * nv * (1 - roughnessSquared) + roughnessSquared)
                                                + nv * sqrt(nl * nl * (1 - roughnessSquared) + roughnessSquared));
                float grazing = 1 - saturate(dot(view, h));
                float fresnel = .0204 + .9796 * Pow4(grazing) * grazing;
                return light.color * (light.distanceAttenuation * light.shadowAttenuation * nl * distribution * visibility * fresnel);
            }

            float3 AdditionalWaterHighlights(float3 positionWS, float2 uv, float3 normal, float3 view, float roughnessSquared)
            {
                float3 highlights = 0;
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = positionWS;
                    inputData.normalizedScreenSpaceUV = uv;
                    #if USE_FORWARD_PLUS || USE_CLUSTER_LIGHT_LOOP
                        [loop] for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); ++lightIndex)
                        {
                            Light light = GetAdditionalLight(lightIndex, positionWS, half4(1, 1, 1, 1));
                            highlights += LocalWaterHighlight(light, normal, view, roughnessSquared);
                        }
                    #endif
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light light = GetAdditionalLight(lightIndex, positionWS, half4(1, 1, 1, 1));
                        highlights += LocalWaterHighlight(light, normal, view, roughnessSquared);
                    LIGHT_LOOP_END
                #endif
                return highlights;
            }

            half4 Frag(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                bool above = IS_FRONT_VFACE(face, true, false);
                float2 uv = GetNormalizedScreenSpaceUV(input.positionCS);
                float3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float3 normal = WaterNormal(input.positionWS.xz);
                // Fine ripples change only the shading normal; the geometric wave remains shared with physics and closure.
                float2 p = input.positionWS.xz - _WaterOrigin.xz;
                float2 ripple = WaterRippleSlope(p, _WaterTime) + WaterCapillarySlope(p, _WaterTime);
                normal = normalize(normal + float3(ripple.x, 0, ripple.y) * _WaterDetailNormalStrength);
                float rawDepth = SampleSceneDepth(uv);
                float3 scenePosition = WaterWorldPosition(uv, rawDepth);
                float surfaceEye = -TransformWorldToView(input.positionWS).z;
                float sceneEye = -TransformWorldToView(scenePosition).z;
                float eyeThickness = WaterIsSky(rawDepth) ? 1e7 : max(0, sceneEye - surfaceEye);
                float3 receiverNormal = WaterReceiverNormal(scenePosition);
                float3 gap = scenePosition - input.positionWS;
                float contactWidth = max(.001, _WaterFoamWidth);
                float contact = 1 - smoothstep(0, contactWidth, abs(dot(gap, receiverNormal)));
                // Reject distant depth discontinuities when estimating the local receiver plane.
                contact *= 1 - smoothstep(3 * contactWidth, 6 * contactWidth, length(gap));
                contact *= above && _WaterFoamWidth > 0 && !WaterIsSky(rawDepth) ? 1 : 0;
                // The water slopes up at a nearby vertical wetting surface. Its changing normal
                // distorts the case edge and reflects real scene light even in a narrow gap.
                normal = normalize(normal + float3(receiverNormal.x, 0, receiverNormal.z)
                    * (contact * _WaterDetailNormalStrength * 2));
                if (!above) normal = -normal;
                // Screen-space refraction responds to surface slopes. Including the unperturbed up normal
                // would shift even a flat interface by the full UV strength, creating a false horizon jump.
                float3 interfaceNormal = above ? float3(0, 1, 0) : float3(0, -1, 0);
                float2 normalVS = TransformWorldToViewDir(normal - interfaceNormal, false).xy;
                float2 refractedUV = saturate(uv + normalVS * _WaterRefraction * saturate(eyeThickness));
                float refractedDepth = SampleSceneDepth(refractedUV);
                float3 refractedPosition = WaterWorldPosition(refractedUV, refractedDepth);
                // Refraction cannot sample an opaque foreground object that lies in front of this water fragment.
                if (!WaterIsSky(refractedDepth) && -TransformWorldToView(refractedPosition).z <= surfaceEye + .02)
                {
                    refractedUV = uv;
                    refractedDepth = rawDepth;
                    refractedPosition = scenePosition;
                }
                half3 background = SampleSceneColor(refractedUV);
                bool sky = WaterIsSky(refractedDepth);
                float3 transmission = background;
                if (above)
                {
                    float dry = sky ? 1 : smoothstep(0, .12, refractedPosition.y - WaterHeight(refractedPosition.xz));
                    dry *= saturate(_WaterRefraction * 250);
                    float path = dry < 1 ? TransmittedDistance(input.positionWS, normal, view, sky, refractedPosition) : 0;
                    float depth = clamp(input.positionWS.y - refractedPosition.y, 0, _WaterOrigin.w);
                    if (!sky && _WaterCausticsStrength > 0 && WaterDomainDistance(refractedPosition) > 0)
                        background = WaterLightReceiver(background, WaterCaustics(refractedPosition, WaterReceiverNormal(refractedPosition), path));

                    if (dry > 0)
                    {
                        // Opaque camera color can contain sky or a dry wall where Snell's ray
                        // really descends into the water. A probe supplies off-screen radiance.
                        float3 downRay = refract(-view, normal, 1.0 / 1.333);
                        float distanceThroughWater = WaterVolumeExit(input.positionWS, downRay);
                        float3 incident = GlossyEnvironmentReflection(downRay, input.positionWS, .45, 1, uv);
                        background = lerp(background, incident, dry);
                        path = lerp(path, distanceThroughWater, dry);
                        depth = lerp(depth, max(0, -downRay.y) * distanceThroughWater, dry);
                    }

                    float downExtinction = dot(_WaterAbsorption.rgb, float3(.2126, .7152, .0722)) + _WaterDensity;
                    float3 scatter = lerp(_WaterShallowColor.rgb, _WaterDeepColor.rgb, 1 - exp(-depth * downExtinction));
                    transmission = WaterTransmit(background, scatter, path, 0, depth);
                }

                float nv = saturate(dot(normal, view));
                float fresnel = WaterInterfaceFresnel(nv, above);
                float3 reflectedRay = reflect(-view, normal);
                float3 normalDx = ddx(normal), normalDy = ddy(normal);
                float variance = .16 * (dot(normalDx, normalDx) + dot(normalDy, normalDy));
                float roughnessSquared = saturate(Pow4(1 - _WaterSmoothness) + variance);
                float probeRoughness = sqrt(sqrt(roughnessSquared));
                float3 reflection = GlossyEnvironmentReflection(reflectedRay, input.positionWS, probeRoughness, 1, uv);

                float pathToReceiver = 0;
                if (!above)
                    pathToReceiver = WaterExitAcrossWave(input.positionWS, reflectedRay, WaterVolumeExit(input.positionWS, reflectedRay));
                float localWeight = smoothstep(.45, .85, _WaterSmoothness) * smoothstep(.035, .09, fresnel);
                if (localWeight > 0)
                {
                    float range = min(12, above ? max(_WaterSize.x, _WaterSize.y) : pathToReceiver);
                    float2 hitUV;
                    float3 hit;
                    float visibility = WaterLocalReflectionHit(input.positionWS, reflectedRay, range, hitUV, hit);
                    float hitDistance = distance(hit, input.positionWS);
                    visibility *= localWeight * (1 - smoothstep(5, 12, hitDistance));
                    if (visibility > 0)
                    {
                        float submerged = WaterHeight(hit.xz) - hit.y;
                        visibility *= above ? 1 - smoothstep(-.04, .08, submerged) : smoothstep(-.04, .08, submerged);
                    }
                    if (visibility > 0)
                    {
                        float3 receiver = SampleSceneColor(hitUV);
                        if (!above && _WaterCausticsStrength > 0)
                        {
                            float2 pixel = _CameraDepthTexture_TexelSize.xy;
                            float2 rightUV = saturate(hitUV + float2(pixel.x, 0));
                            float2 upUV = saturate(hitUV + float2(0, pixel.y));
                            float3 right = WaterWorldPosition(rightUV, SampleSceneDepth(rightUV)) - hit;
                            float3 up = WaterWorldPosition(upUV, SampleSceneDepth(upUV)) - hit;
                            float3 n = SafeNormalize(cross(up, right));
                            if (dot(n, GetWorldSpaceViewDir(hit)) < 0) n = -n;
                            receiver = WaterLightReceiver(receiver, WaterCaustics(hit, n, hitDistance));
                        }
                        reflection = lerp(reflection, receiver, visibility);
                        pathToReceiver = lerp(pathToReceiver, hitDistance, visibility);
                    }
                }
                if (!above)
                    reflection = WaterTransmit(reflection, _WaterFogColor.rgb, pathToReceiver, 0, max(0, -reflectedRay.y * pathToReceiver));

                #if defined(UNITY_COLORSPACE_GAMMA)
                    float3 color = LinearToSRGB(lerp(SRGBToLinear(max(0, transmission)), SRGBToLinear(max(0, reflection)), fresnel));
                #else
                    float3 color = lerp(transmission, reflection, fresnel);
                #endif
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                float lightRoughness = max(.0036, roughnessSquared);
                color += LocalWaterHighlight(sun, normal, view, lightRoughness);
                color += AdditionalWaterHighlights(input.positionWS, uv, normal, view, lightRoughness);

                float coverage = smoothstep(-.35, .70, .6 * ripple.x + .4 * ripple.y + contact * .75);
                float foam = contact * coverage * _WaterFoamStrength;
                color = lerp(color, _WaterFoamColor.rgb, saturate(foam * _WaterFoamColor.a));
                return half4(MixFog(color, input.fog), 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
