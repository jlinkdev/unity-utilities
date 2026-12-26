#ifndef jlinkdev_WATER_COMMON_INCLUDED
#define jlinkdev_WATER_COMMON_INCLUDED

// All consumers use the same phase, displacement and mesh diagonal. Never animate a visual-only vertex offset.
CBUFFER_START(UnityPerMaterial)
float4 _WaterOrigin; // xyz translation, w finite volume depth
float4 _WaterSize;   // xy dimensions, z number of cells along each axis
float _WaterTime;
int _WaterWaveCount;
float4 _WaterWaves[8];      // normalized direction xy, amplitude z, wave number w
float4 _WaterWaveMotion[8]; // angular frequency x, phase y
float4 _WaterShallowColor, _WaterDeepColor, _WaterFogColor, _WaterFoamColor;
float4 _WaterAbsorption, _WaterlineColor;
float _WaterDensity, _WaterRefraction, _WaterSmoothness, _WaterDepthDependentScattering;
float _WaterFoamWidth, _WaterFoamStrength, _WaterDetailNormalStrength;
float _WaterUnderwaterSaturation, _WaterDistortion;
float _WaterlineWidth, _WaterlineStrength;
float _WaterCausticsStrength, _WaterCausticsScale, _WaterCausticsSpeed;
float _WaterCausticsDispersion, _WaterReflectedCausticsStrength, _WaterReflectedCausticsHeight;
CBUFFER_END

float WaterHeight(float2 positionXZ)
{
    float height = _WaterOrigin.y;
    [loop] for (int i = 0; i < min(_WaterWaveCount, 8); ++i)
    {
        float4 wave = _WaterWaves[i];
        float phase = dot(positionXZ - _WaterOrigin.xz, wave.xy) * wave.w +
                      _WaterWaveMotion[i].x * _WaterTime + _WaterWaveMotion[i].y;
        height += sin(phase) * wave.z;
    }
    return height;
}

float3 WaterNormal(float2 positionXZ)
{
    float2 slope = 0;
    [loop] for (int i = 0; i < min(_WaterWaveCount, 8); ++i)
    {
        float4 wave = _WaterWaves[i];
        float phase = dot(positionXZ - _WaterOrigin.xz, wave.xy) * wave.w +
                      _WaterWaveMotion[i].x * _WaterTime + _WaterWaveMotion[i].y;
        slope += cos(phase) * wave.z * wave.w * wave.xy;
    }
    return normalize(float3(-slope.x, 1, -slope.y));
}

// Exact barycentric height of the rendered grid, including points on cell and body boundaries.
// For a=(x,z), b=(x+1,z), c=(x,z+1), d=(x+1,z+1), indices are a,c,b and b,c,d.
float WaterMeshHeight(float2 positionXZ)
{
    float cells = max(1, _WaterSize.z);
    float2 grid = saturate((positionXZ - _WaterOrigin.xz) / _WaterSize.xy + .5) * cells;
    float2 cell = min(floor(grid), cells - 1);
    float2 f = grid - cell;
    float2 stepSize = _WaterSize.xy / cells;
    float2 a = _WaterOrigin.xz - _WaterSize.xy * .5 + cell * stepSize;
    float b = WaterHeight(a + float2(stepSize.x, 0));
    float c = WaterHeight(a + float2(0, stepSize.y));
    float diagonal = 1 - f.x - f.y;
    float2 corner = diagonal >= 0 ? a : a + stepSize;
    float2 edgeWeights = diagonal >= 0 ? f : 1 - f.yx;
    return WaterHeight(corner) * abs(diagonal) + b * edgeWeights.x + c * edgeWeights.y;
}

float WaterDomainDistance(float3 positionWS)
{
    float2 edge = _WaterSize.xy * .5 - abs(positionWS.xz - _WaterOrigin.xz);
    return min(min(edge.x, edge.y), positionWS.y - (_WaterOrigin.y - _WaterOrigin.w));
}

float WaterDeviceDepth(float rawDepth)
{
    #if !UNITY_REVERSED_Z
        return lerp(UNITY_NEAR_CLIP_VALUE, 1, rawDepth);
    #else
        return rawDepth;
    #endif
}

bool WaterIsSky(float rawDepth)
{
    #if UNITY_REVERSED_Z
        return rawDepth <= 0.000001;
    #else
        return rawDepth >= 0.999999;
    #endif
}

float3 WaterWorldPosition(float2 uv, float rawDepth)
{
    return ComputeWorldSpacePosition(uv, WaterDeviceDepth(rawDepth), UNITY_MATRIX_I_VP);
}

// Distance to the finite volume sides or floor from an interior ray origin.
float WaterVolumeExit(float3 origin, float3 direction)
{
    float2 edge = _WaterOrigin.xz + sign(direction.xz) * _WaterSize.xy * .5;
    float2 distances = (edge - origin.xz) / (direction.xz + (abs(direction.xz) < 1e-6) * 1e-6);
    float result = min(abs(direction.x) < 1e-6 ? 1e7 : max(0, distances.x),
                       abs(direction.z) < 1e-6 ? 1e7 : max(0, distances.y));
    if (direction.y < -1e-6)
        result = min(result, max(0, (_WaterOrigin.y - _WaterOrigin.w - origin.y) / direction.y));
    return result;
}

#endif
