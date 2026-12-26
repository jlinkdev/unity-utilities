Shader "jlinkdev/Beams/EditableSamples/Laser Air"
{
    Properties
    {
        _DustDensity("Airborne dust density", Range(0, 2)) = 1
        [HDR] _ScatterTint("Scattered light", Color) = (1.0, 0.024, 0.010, 1)
        [HideInInspector] _BeamColor("Tint", Color) = (1,1,1,1)
        [HideInInspector] _BeamIntensity("Intensity", Float) = 1
        [HideInInspector] _BeamTime("Beam time", Float) = 0
        [HideInInspector] _BeamActivation("Activation", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ScatterTint, _BeamColor;
                float _DustDensity, _BeamTime, _BeamIntensity, _BeamActivation;
            CBUFFER_END

            struct Attributes { float3 positionOS : POSITION; float2 strand : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 world : TEXCOORD0; float2 strand : TEXCOORD1; };
            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.world = TransformObjectToWorld(i.positionOS);
                o.positionCS = TransformWorldToHClip(o.world);
                o.strand = i.strand;
                return o;
            }

            float3 HashCell(float3 p)
            {
                float3 q = frac(p * float3(.1031, .1030, .0973));
                q += dot(q, q.yxz + 33.33);
                return frac((q.xxy + q.yzz) * q.zyx);
            }

            float AirNoise(float3 p)
            {
                float3 cell = floor(p);
                float3 f = frac(p);
                f = f*f*(3-2*f);
                float4 corners0 = float4(HashCell(cell).x, HashCell(cell+float3(1,0,0)).x,
                    HashCell(cell+float3(0,1,0)).x, HashCell(cell+float3(1,1,0)).x);
                cell.z += 1;
                float4 corners1 = float4(HashCell(cell).x, HashCell(cell+float3(1,0,0)).x,
                    HashCell(cell+float3(0,1,0)).x, HashCell(cell+float3(1,1,0)).x);
                float4 z = lerp(corners0, corners1, f.z);
                float2 x = lerp(z.xz, z.yw, f.x);
                return lerp(x.x, x.y, f.y);
            }

            float Motes(float3 p)
            {
                float3 cell = floor(p);
                float3 center = lerp(.18, .82, HashCell(cell));
                float distanceToMote = length(frac(p) - center);
                float footprint = clamp(fwidth(distanceToMote), .012, .18);
                float radius = .056 + .026 * center.y;
                float coverage = 1 - smoothstep(radius - footprint, radius + footprint, distanceToMote);
                return coverage * saturate(radius / footprint) * center.x;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // Evaluate the air in world space. As the bore sweeps, it lights the dust already there.
                float3 air = i.world - float3(.043, .087, -.029) * _BeamTime;
                float cloud = AirNoise(air * 1.75);
                float wisp = AirNoise(air * 7.3 + float3(.07, -.08, .05) * _BeamTime);
                float pockets = smoothstep(.30, .78, cloud * .74 + wisp * .26);
                float radius = abs(i.strand.y);
                float soft = exp2(-8 * radius * radius) * (1 - smoothstep(.66, 1, radius));
                float veil = .115 * pockets * pockets * (.34 + .90*wisp) * soft;
                float boreScatter = .29 * pockets * exp2(-75 * radius * radius);
                float grains = Motes(air * 9.7) * (0.36 + .64*pockets) * soft;
                float ends = smoothstep(0, .012, i.strand.x) * smoothstep(0, .012, 1-i.strand.x);
                float scattering = (veil + boreScatter + grains * .84) * ends * _DustDensity;
                return half4(_ScatterTint.rgb * _BeamColor.rgb * _BeamIntensity * _BeamActivation * scattering, 0);
            }
            ENDHLSL
        }
    }
}
