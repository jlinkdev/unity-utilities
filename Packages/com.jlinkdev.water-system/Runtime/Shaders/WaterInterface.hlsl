#ifndef JLINKDEV_WATER_INTERFACE_INCLUDED
#define JLINKDEV_WATER_INTERFACE_INCLUDED

// Centimetre-scale wave packets break up reflections close to the eye. Each
// direction fades independently before its wavelength becomes smaller than a pixel.
float2 WaterCapillarySlope(float2 position, float time)
{
    float2 warp = position + .018 * float2(sin(dot(position, float2(8, 12)) + time),
                                           sin(dot(position, float2(-13, 6)) - time));
    float3 phase = float3(dot(warp, float2(114, 81)), dot(warp, float2(191, -116)), dot(warp, float2(319, 287)));
    float3 resolved = 1 - smoothstep(.75, 2.8, fwidth(phase));
    float3 waves = resolved * sin(phase + time * float3(-18, 22, -35));
    float packet = .58 + .42 * sin(dot(position, float2(12.2, -8.7)) + 1.9 * time);
    return packet * (float2(.33, .23) * waves.x + float2(.22, -.14) * waves.y + float2(.13, .12) * waves.z);
}

// Unpolarized Fresnel reflectance of an air/water boundary. The transmitted
// cosine becomes zero at the critical angle when the observer is in water.
float WaterInterfaceFresnel(float cosIncident, bool above)
{
    float eta = above ? 1.0 / 1.333 : 1.333;
    float cosTransmitted = sqrt(saturate(1 - eta * eta * (1 - cosIncident * cosIncident)));
    if (cosTransmitted == 0) return 1;
    float s = (eta * cosIncident - cosTransmitted) / (eta * cosIncident + cosTransmitted);
    float p = (cosIncident - eta * cosTransmitted) / (cosIncident + eta * cosTransmitted);
    return .5 * (s * s + p * p);
}

// Interpolate the homogeneous projection of this ray. Conversion to UV happens
// after interpolation so both perspective and orthographic cameras use world metres.
bool WaterReflectionUV(float4 start, float4 change, float distanceAlongRay, out float2 uv)
{
    float4 projected = start + change * distanceAlongRay;
    uv = projected.xy / max(projected.w, .0001);
    return projected.w > 0 && all(uv > 0) && all(uv < 1);
}

float WaterOpaqueEyeDepth(float2 uv)
{
    float raw = SampleSceneDepth(uv);
    return IsPerspectiveProjection() ? LinearEyeDepth(raw, _ZBufferParams) : LinearDepthToEyeDepth(raw);
}

float WaterLocalReflectionHit(float3 origin, float3 direction, float range, out float2 hitUV, out float3 hit)
{
    hitUV = 0;
    hit = origin;
    float4 start = ComputeScreenPos(TransformWorldToHClip(origin));
    float4 change = ComputeScreenPos(TransformWorldToHClip(origin + direction)) - start;
    float eye = -TransformWorldToView(origin).z;
    float eyeSlope = -TransformWorldToViewDir(direction, false).z;
    float previous = 0;
    [loop] for (int i = 1; i <= 6; ++i)
    {
        float distanceAlongRay = range * i * i / 36.0;
        float2 uv;
        float rayDepth = eye + eyeSlope * distanceAlongRay;
        if (!WaterReflectionUV(start, change, distanceAlongRay, uv) || rayDepth < _ProjectionParams.y) break;
        if (rayDepth >= WaterOpaqueEyeDepth(uv))
        {
            float upper = distanceAlongRay;
            [unroll] for (int j = 0; j < 3; ++j)
            {
                float middle = .5 * (previous + upper);
                float2 middleUV;
                WaterReflectionUV(start, change, middle, middleUV);
                if (eye + eyeSlope * middle >= WaterOpaqueEyeDepth(middleUV)) upper = middle;
                else previous = middle;
            }
            WaterReflectionUV(start, change, upper, hitUV);
            hit = WaterWorldPosition(hitUV, SampleSceneDepth(hitUV));
            // A depth jump at a silhouette can look like a crossing. Require the
            // reconstructed geometry to be close to the ray and fade near screen edges.
            float error = distance(hit, origin + direction * upper);
            float edge = min(min(hitUV.x, 1 - hitUV.x), min(hitUV.y, 1 - hitUV.y));
            return smoothstep(.008, .08, edge) * (1 - smoothstep(.04 + .018 * upper, .12 + .07 * upper, error));
        }
        previous = distanceAlongRay;
    }
    return 0;
}

// A rising ray can leave through a wave before reaching the walls of the finite body.
float WaterExitAcrossWave(float3 surface, float3 ray, float path)
{
    if (ray.y > 0)
    {
        float3 end = surface + ray * path;
        if (end.y > WaterMeshHeight(end.xz))
        {
            float inside = 0, outside = path;
            [loop] for (int i = 0; i < 5; ++i)
            {
                float t = .5 * (inside + outside);
                float3 waveSample = surface + ray * t;
                if (waveSample.y < WaterMeshHeight(waveSample.xz)) inside = t;
                else outside = t;
            }
            return inside;
        }
    }
    return path;
}

#endif
