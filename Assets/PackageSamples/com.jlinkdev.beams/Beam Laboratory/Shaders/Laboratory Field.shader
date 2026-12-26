Shader "jlinkdev/Beams/EditableSamples/Laboratory Field"
{
    Properties
    {
        [KeywordEnum(Tractor, Plasma, Tether)] _Field("Field", Float) = 0
        _FlowTex("Plasma flow (linear)", 2D) = "gray" {}
        [Header(Mining Plasma)]
        _CoreSpeed("Core travel (beam lengths per second)", Float) = 1.35
        _SheathSpeed("Sheath travel (beam lengths per second)", Float) = 0.47
        _EddySpeed("Eddy travel (beam lengths per second)", Float) = -0.24
        _PlasmaFlicker("Local intensity variation", Range(0,0.4)) = 0.19
        [Header(Golden Tether)]
        _TwistSpeed("Filament travel (beam lengths per second)", Float) = 0.22
        _TransferSpeed("Transfer travel (beam lengths per second)", Float) = 0.89
        _TransferStrength("Transfer brightness", Range(0,2)) = 1
        [Header(Tractor Stream)]
        _RingRate("Returning rings per second", Float) = 2.875
        [HideInInspector] _BeamTime("Beam time", Float) = 0
        [HideInInspector] _BeamIntensity("Intensity", Float) = 1
        [HideInInspector] _BeamColor("Tint", Color) = (1,1,1,1)
        [HideInInspector] _BeamActivation("Activation", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend One One
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _FIELD_TRACTOR _FIELD_PLASMA _FIELD_TETHER
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_FlowTex);
            SAMPLER(sampler_FlowTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _BeamColor;
                float _Field, _BeamTime, _BeamIntensity, _BeamActivation;
                float _CoreSpeed, _SheathSpeed, _EddySpeed, _PlasmaFlicker;
                float _TwistSpeed, _TransferSpeed, _TransferStrength, _RingRate;
            CBUFFER_END

            // Coordinates supplied by BeamRibbonRenderer, including its transported tube frame.
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 strand : TEXCOORD0;
                float2 distanceWidth : TEXCOORD1;
                float4 tube : TEXCOORD3;
                half4 color : COLOR;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 strand : TEXCOORD0;
                float facing : TEXCOORD1;
                float4 filaments : TEXCOORD2;
                half4 color : COLOR;
            };
            Varyings Vert(Attributes input)
            {
                Varyings o;
                float3 p = TransformObjectToWorld(input.positionOS.xyz);
                o.facing = 1;
                o.filaments = 0;
                #if !defined(_FIELD_PLASMA)
                    float3 normal = TransformObjectToWorldDir(input.normalOS);
                    float3 tangent = TransformObjectToWorldDir(input.tangentOS.xyz);
                    float3 binormal = normalize(cross(tangent, normal));
                    float3 view = GetWorldSpaceNormalizeViewDir(p);
                    #if defined(_FIELD_TETHER)
                        // Project both helices onto the ribbon so even subpixel threads remain antialiased.
                        float u = input.strand.x;
                        float twistTime = _TwistSpeed * _BeamTime;
                        float phaseA = 16.8 * (u - twistTime) + 0.24 * sin(8*u - 6*twistTime);
                        float phaseB = 19.1 * (u - 1.31*twistTime) + PI + 0.32 * sin(6*u - 4*twistTime);
                        float envelope = pow(max(0, sin(PI*u)), 0.55);
                        float3 side = cross(tangent,view);
                        side /= max(0.0001,length(side));
                        float3 orbitA = normal * cos(phaseA) + binormal * sin(phaseA);
                        float3 orbitB = normal * cos(phaseB) + binormal * sin(phaseB);
                        o.filaments = float4(dot(orbitA,side) * 0.74 * envelope,
                            dot(orbitB,side) * 0.61 * envelope, dot(orbitA,view), dot(orbitB,view));
                    #else
                        // A gentle flare, with a genuinely open, thin-walled volume.
                        float3 radial = normal * input.tube.x + binormal * input.tube.y;
                        p += radial * input.tube.w * (lerp(0.46, 1, input.strand.x) - 1);
                        o.facing = dot(radial, view);
                    #endif
                #endif
                o.positionCS = TransformWorldToHClip(p);
                o.strand = input.strand;
                o.color = input.color;
                return o;
            }

            float3 Tractor(float u, float facing)
            {
                // Equal increments of phase occupy progressively less space approaching the emitter.
                // Bow the tension fronts slightly in the direction of the pull.
                float waveU = max(0, u - facing * lerp(0.001, 0.0068, u));
                float phase = 22 * log2(1 + 6*waveU) / log2(7.0) + _RingRate * _BeamTime;
                float crestDistance = abs(frac(phase + 0.5) - 0.5);
                float aa = max(fwidth(phase), 0.0001);
                float crest = 1 - smoothstep(0.41*aa, 1.18*aa, crestDistance);
                float alongPixel = fwidth(u);
                // Omit the renderer's solid end caps. A thin terminal rim meets the absorber.
                clip(alongPixel - 0.0000001);
                crest = max(crest, 1 - smoothstep(0.4,1.6,abs(waveU-0.993)/max(alongPixel,0.00001)));
                float halo = exp2(-crestDistance / max(0.022, 1.85*aa));
                float rim = pow(saturate(1 - abs(facing)), 3.7);
                float front = smoothstep(-0.2, 0.43, facing);
                float wake = exp2(-8*frac(phase));
                float3 body = float3(0.0005, 0.023, 0.022) * (0.64 + rim*4 + wake*1.7);
                float3 ring = float3(0.23, 2.4, 2.15) * crest + float3(0, 0.30, 0.27) * halo;
                return body + ring * lerp(0.055, 1, front);
            }

            float3 Plasma(float u, float v)
            {
                float t = _BeamTime;
                float opening = lerp(0.42, 1, smoothstep(0,0.032,u));
                float contact = lerp(0.32, 1, smoothstep(0,0.038,1-u));
                v /= opening*contact;
                float interior = smoothstep(0,0.065,u) * smoothstep(0,0.055,1-u);
                float coreU = u - t * _CoreSpeed;
                float sheathU = u - t * _SheathSpeed;
                float eddyU = u - t * _EddySpeed;
                float axialNoise = SAMPLE_TEXTURE2D(_FlowTex,sampler_FlowTex,float2(2.2*coreU,0.23+0.13*v)).r;
                float sheathNoise = SAMPLE_TEXTURE2D(_FlowTex,sampler_FlowTex,float2(2.7*sheathU+0.41,0.61+0.45*v)).r;
                float eddies = SAMPLE_TEXTURE2D(_FlowTex,sampler_FlowTex,float2(4.4*eddyU-0.16,0.84-0.79*v)).r;

                // Fast white-hot knots overtake the slower jet. Local fluctuations never interrupt the bore.
                float y = v - interior * (0.082*sin(21*sheathU) + 0.15*(sheathNoise-0.5));
                float bore = y - interior * 0.14*(axialNoise-0.5);
                float surge = smoothstep(0.26,0.90,0.60*axialNoise + 0.40*(0.5+0.5*cos(28*coreU)));
                float flicker = 1 + _PlasmaFlicker * (0.57*sin(54*t+31*u+4*axialNoise) +
                                                       0.43*sin(79*t-43*u+5*eddies));
                float narrowCore = exp2(-185*bore*bore);
                float3 energy = float3(2.9,0.89,0.13) * narrowCore;
                energy += float3(2.5,2.1,1.2) * narrowCore * surge;
                energy += float3(0.96,0.16,0.008) * exp2(-18*bore*bore) * (0.55+surge);
                energy *= flicker;

                // The amber compression cells expand and contract around the bore. Slower
                // broken currents and a counterflowing outer edge stay visible through their gaps.
                float cellPhase = 26*sheathU + 0.95*sin(8*eddyU) + 2.2*(sheathNoise-0.5);
                float cellRadius = 0.19 + 0.36*(0.5+0.5*cos(cellPhase));
                float cellDistance = abs(y) - cellRadius;
                float cell = exp2(-76*cellDistance*cellDistance) * smoothstep(0.20,0.84,sheathNoise);
                energy += float3(1.15,0.22,0.009) * cell;
                float boundary = 0.65 + 0.33*eddies;
                float skin = 1 - smoothstep(boundary-0.23,boundary,abs(y));
                energy += float3(0.26,0.038,0.002) * skin * (0.18+sheathNoise);
                [unroll] for (int i = 0; i < 4; i++)
                {
                    float lane = (i-1.5)*0.41;
                    float forwardPhase = (29+3*i)*(sheathU - 0.11*i*t*_SheathSpeed);
                    float center = lane + interior*(0.14*sin(forwardPhase+2.1*i) +
                                         0.085*sin(57*eddyU-i*1.8) + 0.19*(eddies-0.5));
                    float strand = exp2(-33*abs(y-center));
                    float breakup = smoothstep(0.16,0.82,0.55*sheathNoise+0.45*eddies+0.11*sin(forwardPhase));
                    energy += float3(1.55,0.32,0.012) * strand * breakup * skin;
                }
                return energy * smoothstep(0,0.095,1-abs(v));
            }

            float ThreadLight(float y, float center)
            {
                float distance = abs(y - center);
                float aa = max(0.019, fwidth(y-center));
                float wire = 1 - smoothstep(0.012,0.012 + aa,distance);
                return wire + 0.15*exp2(-15*distance);
            }

            float3 Tether(float u, float y, float4 filaments)
            {
                // Signed distance along the bent strand: negative is the wake behind each transfer.
                float offset = (frac((u-_BeamTime*_TransferSpeed)/0.90 + 0.5) - 0.5) * 0.90;
                float head = exp2(-4300*offset*offset) * _TransferStrength;
                float wake = exp2(-abs(offset) * (offset < 0 ? 23 : 132)) * _TransferStrength;
                float twistA = ThreadLight(y,filaments.x) * (0.76+0.31*filaments.z);
                float twistB = ThreadLight(y,filaments.y) * (0.70+0.27*filaments.w);
                float3 energy = float3(1.91,0.83,0.18) * twistA + float3(1.56,0.79,0.28) * twistB;
                float spine = ThreadLight(y,0);
                energy += float3(0.84,0.40,0.10) * spine;
                energy += float3(1.75,0.93,0.26) * wake * (spine + 0.4*(twistA+twistB));
                energy += float3(4.1,2.8,1.25) * head * exp2(-36*y*y);
                energy += float3(0.65,0.29,0.045) * wake * exp2(-5*y*y);
                return energy;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 light;
                #if defined(_FIELD_PLASMA)
                    light = Plasma(i.strand.x, i.strand.y);
                #elif defined(_FIELD_TETHER)
                    light = Tether(i.strand.x, i.strand.y, i.filaments);
                #else
                    light = Tractor(i.strand.x, i.facing);
                #endif
                return half4(light * i.color.rgb * _BeamColor.rgb * _BeamIntensity * _BeamActivation, 0);
            }
            ENDHLSL
        }
    }
}
