Shader "Hidden/JLink/Procedural Eyes/Human Iris Bake"
{
    Properties
    {
        [HideInInspector] _HumanPatternSeed("Eye seed", Vector) = (0,0,0,0)
        [HideInInspector] _HumanPatternTraits("Person traits", Vector) = (0,0,0,0)
        [HideInInspector] _HumanPatternMorphology("Spokes, opening size, pigment distribution, relief", Vector) = (0.5,0.5,0.5,0.5)
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma editor_sync_compilation
            #pragma vertex BakeVertex
            #pragma fragment BakeFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "HumanIrisPattern.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _HumanPatternSeed;
            float4 _HumanPatternTraits;
            float4 _HumanPatternMorphology;
            CBUFFER_END

            struct BakeAttributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };
            struct BakeVaryings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };
            BakeVaryings BakeVertex(BakeAttributes input)
            {
                BakeVaryings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }
            float4 BakeFragment(BakeVaryings input) : SV_Target
            {
                return GenerateHumanIrisPattern(input.uv.x, input.uv.y, _HumanPatternSeed,
                    _HumanPatternTraits, _HumanPatternMorphology);
            }
            ENDHLSL
        }
    }
}
