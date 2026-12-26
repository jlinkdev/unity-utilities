Shader "jlinkdev/Water System/EditableSamples/Flume Daylight"
{
    Properties
    {
        [HDR] _Horizon ("Daylight haze", Color) = (1.09,1.20,1.31,1)
        [HDR] _Zenith ("Clear upper sky", Color) = (.45,.73,1.13,1)
        _SunDirection ("Direction to sun", Vector) = (0,1,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            #include "CourtyardSky.hlsl"

            half4 _Horizon, _Zenith;
            float4 _SunDirection;
            struct Varyings { float4 clip : SV_POSITION; float3 direction : TEXCOORD0; };
            Varyings Vert(float4 position : POSITION)
            {
                Varyings output;
                output.clip = UnityObjectToClipPos(position);
                output.direction = position.xyz;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float3 ray = normalize(input.direction);
                float altitude = saturate(ray.y);
                float haze = exp(-altitude * 2.6);
                float facingSun = saturate(dot(ray, _SunDirection.xyz));
                float aureole = pow(facingSun, 56);
                float disc = smoothstep(cos(radians(1.1)), cos(radians(.26)), facingSun);
                half3 sky = lerp(_Zenith.rgb, _Horizon.rgb, haze);
                // A wider aureole also survives filtering in the courtyard's reflection probe.
                sky += half3(1.0, .78, .51) * (.8 * aureole + 6 * disc);
                return half4(sky + CourtyardCloudRadiance(ray, 0), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
