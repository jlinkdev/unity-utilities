Shader "jlinkdev/Beams/EditableSamples/Graphite Calibration Tiles"
{
    Properties
    {
        _TileSize ("Tile size (metres)", Float) = 1.25
        _WallZ ("Back wall depth", Float) = 4.9
        _EmitterShadow ("Emitter floor shadow (XZ, radii)", Vector) = (-4.25, .25, .78, .4)
        _AbsorberShadow ("Absorber floor shadow (XZ, radii)", Vector) = (3.62, 1.43, 1.02, .48)
        _ShadowDensity ("Emitter and absorber shadow densities", Vector) = (1, 1, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Name "Chamber"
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

            CBUFFER_START(UnityPerMaterial)
                float _TileSize, _WallZ;
                float4 _EmitterShadow, _AbsorberShadow, _ShadowDensity;
            CBUFFER_END
            struct Attributes { float3 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 clip : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; };
            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.world = TransformObjectToWorld(i.positionOS);
                o.normal = TransformObjectToWorldNormal(i.normalOS);
                o.clip = TransformWorldToHClip(o.world);
                return o;
            }
            float Hash(float2 p)
            {
                float3 q = frac(float3(p.xyx) * .1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }
            float Mottle(float2 p)
            {
                float2 t = frac(p);
                t = t * t * (3 - 2 * t);
                float2 c = floor(p);
                return lerp(lerp(Hash(c), Hash(c + float2(1,0)), t.x),
                            lerp(Hash(c + float2(0,1)), Hash(c + 1), t.x), t.y);
            }
            float Shadow(float2 p, float4 ellipse, float skew)
            {
                float2 offset = p - ellipse.xy;
                offset.y += offset.x * skew;
                float2 d = offset / ellipse.zw;
                return exp2(-1.8 * dot(d, d));
            }
            half4 Frag(Varyings i) : SV_Target
            {
                bool floorSurface = i.normal.y > .5;
                float2 p = floorSurface ? float2(i.world.x, _WallZ - i.world.z) : i.world.xy;
                float2 uv = (p + float2(.75, 0)) / max(_TileSize, .001);
                float2 footprint = max(fwidth(uv), .0001);
                float2 edge = abs(frac(uv + .5) - .5);
                float2 joint = 1 - smoothstep(footprint * .08, footprint * .78 + .0012, edge);
                float2 bevel = abs(frac(uv + .497) - .5);
                float2 glint = 1 - smoothstep(0, footprint * .9 + .0015, bevel);
                float seams = max(joint.x, joint.y);
                float rims = max(glint.x, glint.y);
                float mottling = (Mottle(p * 1.26) - .5) * .17 + (Mottle(p * 4.5) - .5) * .13
                               + (Mottle(p * 18) - .5) * .070 + (Hash(floor(uv)) - .5) * .050;
                float centerLight = exp2(-.024 * i.world.x * i.world.x);
                float3 tile;
                if (floorSurface)
                {
                    float light = .030 + centerLight * .023;
                    float wallDistance = max(0, _WallZ - i.world.z);
                    light *= .48 + .52 * smoothstep(0, 3.1, wallDistance);
                    light *= 1 - .30 * smoothstep(4.4, 8.6, wallDistance);
                    float shade = max(_ShadowDensity.x * Shadow(i.world.xz, _EmitterShadow, -.08),
                                      _ShadowDensity.y * Shadow(i.world.xz, _AbsorberShadow, .32));
                    light *= 1 - .80 * shade;
                    tile = light * float3(.92, .99, 1.06);
                }
                else
                {
                    float light = .014 + centerLight * (.0105 + .0042 * exp2(-.08 * (p.y - 3) * (p.y - 3)));
                    light *= 1 - .19 * exp2(-p.y * 12);
                    tile = light * float3(.96, 1, 1.095);
                }
                tile *= 1 + mottling + .28 * rims - .27 * seams;
                InputData inputData = (InputData)0;
                inputData.positionWS = i.world;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.clip);
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, i.world);
                    tile += .027 * l.color * l.distanceAttenuation * saturate(dot(i.normal, l.direction));
                    if (floorSurface)
                    {
                        float3 reflected = reflect(-GetWorldSpaceNormalizeViewDir(i.world), i.normal);
                        float azimuth = dot(normalize(reflected.xz + .00001), normalize(l.direction.xz + .00001));
                        float sheen = pow(saturate(azimuth), 260) * pow(saturate(dot(reflected,l.direction)), 8);
                        tile += 3.4 * sheen * l.color * l.distanceAttenuation * (1 + mottling);
                    }
                LIGHT_LOOP_END
                #if defined(UNITY_COLORSPACE_GAMMA)
                    tile = LinearToSRGB(tile);
                #endif
                return half4(tile, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Unlit/DepthOnly"
        UsePass "Universal Render Pipeline/Unlit/DepthNormalsOnly"
    }
}
