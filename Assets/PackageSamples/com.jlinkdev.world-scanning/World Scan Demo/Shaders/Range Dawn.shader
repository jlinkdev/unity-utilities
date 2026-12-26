Shader "jlinkdev/World Scanning/EditableSamples/Range Dawn"
{
    Properties
    {
        _Horizon ("Horizon", Color) = (.90,.66,.62,1)
        _Glow ("Sunward horizon", Color) = (1,.83,.68,1)
        _UpperSky ("Upper sky", Color) = (.32,.47,.70,1)
        _Zenith ("Zenith", Color) = (.20,.33,.54,1)
        _SunAzimuth ("Sun azimuth (degrees from +Z)", Float) = -64
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Horizon, _Glow, _UpperSky, _Zenith;
                float _SunAzimuth;
            CBUFFER_END

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vert(float3 position : POSITION)
            {
                Varyings output;
                output.clip = TransformObjectToHClip(position);
                output.direction = position;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 ray = normalize(input.direction);
                float height = max(0, ray.y);
                float bearing = radians(_SunAzimuth);
                float towardSun = dot(ray.xz, float2(sin(bearing), cos(bearing)));
                float glow = smoothstep(-.10, .88, towardSun);
                half3 lowSky = lerp(_Horizon.rgb, _Glow.rgb, glow);
                half3 highSky = lerp(_UpperSky.rgb, _Zenith.rgb, smoothstep(.24, .85, height));
                // The warm air is deepest on the sunward side. It grades into clear blue well below the zenith.
                float haze = exp(-height * lerp(10.5, 3.0, glow));
                half3 sky = lerp(highSky, lowSky, haze);
                return half4(sky, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
