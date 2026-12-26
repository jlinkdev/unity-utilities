#ifndef JLINKDEV_WATER_LABORATORY_SKY_INCLUDED
#define JLINKDEV_WATER_LABORATORY_SKY_INCLUDED

// A high bank of sunlit cloud outside the courtyard appears in the open sky and
// in polished metal. Integrate its angular extent over the material's reflection cone.
half3 CourtyardCloudRadiance(float3 direction, float perceptualRoughness)
{
    const float3 center = float3(-.9, .32, -.3);
    float3 horizontal = normalize(cross(float3(0, 1, 0), center));
    float3 vertical = cross(center, horizontal);
    float2 offset = float2(dot(direction, horizontal), dot(direction, vertical));
    const float2 extent = float2(.095, .17);
    float blur = .35 * perceptualRoughness * perceptualRoughness;
    float2 variance = extent * extent + blur * blur;
    float energy = extent.x * extent.y * rsqrt(variance.x * variance.y);
    float radiance = exp(-dot(offset * offset, rcp(variance))) * energy;
    return half3(4.2, 3.55, 2.85) * radiance * smoothstep(.72, .94, dot(direction, center));
}

#endif
