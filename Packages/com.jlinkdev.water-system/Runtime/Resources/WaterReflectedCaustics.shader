Shader "Hidden/jlinkdev/Water System/Reflected Caustics"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Sunlight reflected by water"
            ZWrite Off
            ZTest Equal
            Cull Off
            ColorMask RGB
            // Light modulates the existing opaque receiver and retains its material detail.
            Blend DstColor One
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _FORWARD_PLUS _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            // A point on the water can be off screen or hidden by the wall. Sample its world-space shadow.
            #define _SURFACE_TYPE_TRANSPARENT 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../Shaders/WaterOptics.hlsl"
            #include "../Shaders/WaterWallPatches.hlsl"

            float _WaterShadowCascadeCount;
            struct Attributes { float3 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            struct WaveGroup
            {
                float height;
                float2 slope;
                float3 curvature; // xx, xz, zz
            };

            WaveGroup SampleWaveGroup(float2 sourceXZ, float radius)
            {
                WaveGroup group = (WaveGroup)0;
                group.height = _WaterOrigin.y;
                [loop] for (int i = 0; i < min(_WaterWaveCount, 8); ++i)
                {
                    float4 wave = _WaterWaves[i];
                    float phase = dot(sourceXZ - _WaterOrigin.xz, wave.xy) * wave.w +
                                  _WaterWaveMotion[i].x * _WaterTime + _WaterWaveMotion[i].y;
                    float sine, cosine;
                    sincos(phase, sine, cosine);
                    // Average wave slopes across this patch of water. Unresolved ripples
                    // broaden the reflected cone and are represented by the focus texture.
                    float kr = wave.w * radius;
                    float amplitude = wave.z * exp2(-.72135 * kr * kr);
                    group.height += amplitude * sine;
                    group.slope += amplitude * wave.w * cosine * wave.xy;
                    group.curvature -= amplitude * wave.w * wave.w * sine *
                                       float3(wave.x * wave.x, wave.x * wave.y, wave.y * wave.y);
                }
                return group;
            }

            float3 ReflectedRay(float3 sun, float2 slope)
            {
                return reflect(-sun, normalize(float3(-slope.x, 1, -slope.y)));
            }

            float SourceVisibility(float2 sourceXZ, float height)
            {
                float footprint = WaterCausticFootprint(sourceXZ);
                if (footprint <= 0) return 0;
                float3 sourceWS = float3(sourceXZ.x, height + .025, sourceXZ.y);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    uint cascade = _WaterShadowCascadeCount > 1 ? ComputeCascadeIndex(sourceWS) : 0;
                    float4 shadow = float4(mul(_MainLightWorldToShadow[cascade], float4(sourceWS, 1)).xyz, 0);
                #else
                    float4 shadow = TransformWorldToShadowCoord(sourceWS);
                #endif
                float visibility = MainLightRealtimeShadow(shadow);
                #if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                    float strength = GetMainLightShadowParams().x;
                    if (strength > .001) visibility = saturate(1 - (1 - visibility) / strength);
                #endif
                return footprint * visibility;
            }

            // Each area of water reflects a finite bundle. Its changing slope steers the
            // center, and its curvature maps a circular patch into an ellipse as it travels.
            float3 ReflectedBundle(float2 center, float spacing, float2 flatSource,
                                  float3 receiver, float3 normal, float3 sun, float3 receiverDx, float3 receiverDy)
            {
                float2 nominal = (center - flatSource) / spacing;
                float support = 1 - smoothstep(.96, 1.38, max(abs(nominal.x), abs(nominal.y)));
                if (support <= 0 || WaterCausticFootprint(center) <= 0) return 0;
                float radius = .49 * spacing;
                WaveGroup group = SampleWaveGroup(center, .51 * radius);
                float3 ray = ReflectedRay(sun, group.slope);
                float incidence = saturate(dot(normal, -ray));
                float height = receiver.y - group.height;
                if (height <= 0 || height >= _WaterReflectedCausticsHeight || ray.y <= .08 || incidence <= 0) return 0;
                float2 q = ray.xz / ray.y;
                float invNormalLength2 = rcp(1 + dot(group.slope, group.slope));
                float b = ray.y + sun.y;
                float2 db = -2 * (sun.xz + b * group.slope) * invNormalLength2;
                float2 dqdx = (float2(-b, 0) - (group.slope + q) * db.x) / ray.y;
                float2 dqdz = (float2(0, -b) - (group.slope + q) * db.y) / ray.y;
                float3 h = group.curvature;
                float2 jx = float2(1, 0) - q * group.slope.x + height * (dqdx * h.x + dqdz * h.y);
                float2 jz = float2(0, 1) - q * group.slope.y + height * (dqdx * h.y + dqdz * h.z);
                float angular = .20 + .071 * height / (radius * max(.24, ray.y));
                float variance = angular * angular;
                float xx = jx.x * jx.x + jz.x * jz.x + variance;
                float zz = jx.y * jx.y + jz.y * jz.y + variance;
                float xz = jx.x * jx.y + jz.x * jz.y;
                float jacobian = jx.x * jz.y - jx.y * jz.x;
                float det = max(.012, jacobian * jacobian + variance * (dot(jx,jx) + dot(jz,jz) + variance));
                float2x2 inverseEllipse = float2x2(zz, -xz, -xz, xx) / det;
                float2x2 toSource = mul(float2x2(jx, jz), inverseEllipse);
                float2 miss = receiver.xz - center - height * q;
                float2 inverseMiss = mul(inverseEllipse, miss);
                float distance2 = max(0, dot(miss, inverseMiss) / (radius * radius));
                // Integrate energy over the ellipse, including angular spread from unresolved ripples.
                float irradiance = (1 / (2 * PI * .49 * .49)) * support * exp2(-.72135 * distance2) * rsqrt(det);
                if (irradiance < .003) return 0;

                // The covariance also gives the mean emitting position for this particular receiver.
                float2 sourceOffset = mul(toSource, miss);
                float2 source = center + sourceOffset;
                float2 nearOffset = .57 * sourceOffset;
                float visibility = .63 * SourceVisibility(center + nearOffset, group.height + dot(group.slope, nearOffset)) +
                                   .37 * SourceVisibility(source, group.height + dot(group.slope, sourceOffset));
                if (visibility <= 0) return 0;
                float2 uv = WaterCausticUV(source) * .81;
                float2 projectedDx = receiverDx.xz - receiverDx.y * q;
                float2 projectedDy = receiverDy.xz - receiverDy.y * q;
                float texelsPerMeter = 384 * .81 * (_WaterCausticsScale / 7.2);
                float2 dx = texelsPerMeter * mul(toSource, projectedDx);
                float2 dy = texelsPerMeter * mul(toSource, projectedDy);
                float mip = max(.5 * log2(max(1, max(dot(dx, dx), dot(dy, dy)))), .87 + .25 * height);
                float4 band = 16 * SAMPLE_TEXTURE2D_ARRAY_LOD(_WaterCausticFocus, sampler_WaterCausticFocus, uv, 3, mip);
                float reflected = lerp(band.r, band.g, smoothstep(.5, 1.35, height));
                reflected = lerp(reflected, band.b, smoothstep(1.35, 2.8, height));
                reflected = lerp(reflected, band.a, smoothstep(2.8, 5.2, height));
                reflected = lerp(reflected, band.g, .24 * smoothstep(.65, 1.9, rsqrt(det)));
                float falloff = (1 - smoothstep(.5 * _WaterReflectedCausticsHeight, _WaterReflectedCausticsHeight, height)) *
                                smoothstep(0, min(.12, .2 * _WaterReflectedCausticsHeight), height);
                float energy = incidence * irradiance * visibility * falloff * (.69 + .39 * reflected);
                return float3(energy, energy * (source - flatSource));
            }

            float ShortWaveFocus(float2 uv, float height)
            {
                float2 dx = ddx(uv) * 384, dy = ddy(uv) * 384;
                float mip = max(.5 * log2(max(1, max(dot(dx, dx), dot(dy, dy)))), .75 + .18 * height);
                float2 focus = 16 * SAMPLE_TEXTURE2D_ARRAY_LOD(_WaterCausticFocus, sampler_WaterCausticFocus, uv, 3, mip).rg;
                return lerp(focus.r, focus.g, .14);
            }

            half4 Frag(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Light sun = GetMainLight();
                if (sun.direction.y <= .025 || sun.distanceAttenuation <= 0) return 0;
                float3 normal = normalize(input.normalWS) * IS_FRONT_VFACE(face, 1, -1);
                UNITY_BRANCH if (_WaterWallMode == 1)
                {
                    float3 gain = sun.color * (WaterWallPatchLight(input.positionWS, normal) *
                                               sun.distanceAttenuation * _WaterReflectedCausticsStrength);
                    #if defined(UNITY_COLORSPACE_GAMMA)
                        gain = LinearToSRGB(1 + gain) - 1;
                    #endif
                    return half4(gain, 0);
                }
                float height = input.positionWS.y - _WaterOrigin.y;
                float maxHeight = 0;
                [loop] for (int i = 0; i < min(_WaterWaveCount, 8); ++i) maxHeight += abs(_WaterWaves[i].z);
                if (height < -maxHeight || height > _WaterReflectedCausticsHeight + maxHeight || normal.y > .999) return 0;
                float2 flatSource = input.positionWS.xz + height * sun.direction.xz / sun.direction.y;
                float spacing = min(clamp(5.55 / _WaterCausticsScale, .8, 3), .40 * min(_WaterSize.x, _WaterSize.y));
                float2 grid = (flatSource - _WaterOrigin.xz) / spacing;
                float2 nearest = floor(grid + .5);
                float3 receiverDx = ddx(input.positionWS);
                float3 receiverDy = ddy(input.positionWS);
                float3 bundles = 0;
                [unroll] for (int z = -1; z <= 1; ++z)
                {
                    [unroll] for (int x = -1; x <= 1; ++x)
                    {
                        float2 cell = nearest + float2(x,z);
                        float2 hash = frac(float2(dot(cell, float2(.3247,.7583)), dot(cell, float2(.6743,.2957))));
                        float2 jitter = .21 * (hash - .5);
                        float2 center = (cell + jitter) * spacing + _WaterOrigin.xz;
                        bundles += ReflectedBundle(center, spacing, flatSource, input.positionWS, normal, sun.direction, receiverDx, receiverDy);
                    }
                }
                // Remove the unfocused return spread over the rest of the room.
                float light = bundles.x;
                float2 meanSource = flatSource + .29 * bundles.yz / max(.03, light);
                // Crossing short-wave trains add fine folds inside the larger returning
                // patches. Sample both near-focus responses at their water-side sources.
                float2 crest = _WaterWaveCount > 0 ? _WaterWaves[0].yx * float2(-1, 1) : float2(.6, .8);
                float2 microUV = WaterCausticUV(meanSource);
                float2 fineUV = 1.66 * float2(dot(microUV, crest), dot(microUV, float2(-crest.y, crest.x)));
                float2 crossing = _WaterWaveCount > 1 ? _WaterWaves[1].xy : float2(-crest.y, crest.x);
                float slopeSpread = .07 * _WaterDetailNormalStrength;
                if (_WaterWaveCount > 1) slopeSpread += abs(_WaterWaves[1].z * _WaterWaves[1].w);
                float2 otherSource = meanSource + crossing * (2 * min(.18, slopeSpread) * height / max(.3, sun.direction.y));
                microUV = WaterCausticUV(otherSource);
                float2 otherUV = 1.91 * float2(dot(microUV, crossing), dot(microUV, float2(-crossing.y, crossing.x))) + float2(.28, .61);
                float detailA = ShortWaveFocus(fineUV, height);
                float detailB = ShortWaveFocus(otherUV, height);
                float interlaced = .53 * detailA + .47 * detailB;
                float fineGain = .39 + .46 * min(4, interlaced) + .45 * smoothstep(1.15, 3.8, interlaced);
                float margin = light - .265;
                float focus = max(0, .5 * (margin + sqrt(margin * margin + .018)) - .0161);
                float3 gain = sun.color * (2.12 * focus * fineGain * sun.distanceAttenuation * _WaterReflectedCausticsStrength);
                #if defined(UNITY_COLORSPACE_GAMMA)
                    gain = LinearToSRGB(1 + gain) - 1;
                #endif
                return half4(gain, 0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
