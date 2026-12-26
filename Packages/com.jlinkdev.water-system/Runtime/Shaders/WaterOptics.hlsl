#ifndef JLINKDEV_WATER_OPTICS_INCLUDED
#define JLINKDEV_WATER_OPTICS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "WaterCommon.hlsl"

TEXTURE2D_ARRAY(_WaterCausticFocus);
SAMPLER(sampler_WaterCausticFocus);

// Three periodic slices contain linear RGB irradiance at increasing focusing distances.
// Alpha holds the same rippled surface focused at a single central wavelength.
// A fourth slice holds reflected irradiance at four heights above the water.
// An unfocused surface averages one unit of energy. Sixteen units encode to texture white.
float2 WaterCausticUV(float2 sourceXZ)
{
    float2 p = (sourceXZ - _WaterOrigin.xz) * (_WaterCausticsScale / 7.2);
    float time = _WaterTime * _WaterCausticsSpeed;
    float2 flow = float2(sin(5.3 * p.y + .85 * time), cos(4.7 * p.x - .7 * time));
    flow += .45 * float2(sin(8.1 * p.x - 3.7 * p.y - time), cos(5.6 * p.y + 2.9 * p.x + time));
    return p + .026 * flow + time * float2(.012, -.009);
}

float WaterCausticFootprint(float2 sourceXZ)
{
    float2 edge = _WaterSize.xy * .5 - abs(sourceXZ - _WaterOrigin.xz);
    return saturate(min(edge.x, edge.y) / max(.01, min(.25, min(_WaterSize.x, _WaterSize.y) * .05)));
}

// Combine the screen pixel footprint with a small forward-scattering cone in the
// receiver plane. The covariance sum keeps elongated screen pixels anisotropic.
void WaterFocusGradients(float2 uv, float path, out float2 dx, out float2 dy)
{
    dx = ddx(uv);
    dy = ddy(uv);
    if (_WaterDepthDependentScattering <= 0) return;

    float opticalDepth = _WaterDensity * path;
    float radius = .010 * path * opticalDepth * smoothstep(.28, 1.12, opticalDepth) * (_WaterCausticsScale / 7.2);
    float2 du = float2(dx.x, dy.x);
    float2 dv = float2(dx.y, dy.y);
    float variance = radius * radius;
    float widthU = sqrt(max(1e-12, dot(du, du) + variance));
    float shear = dot(du, dv) / widthU;
    dx = float2(widthU, shear);
    dy = float2(0, sqrt(max(1e-12, dot(dv, dv) + variance - shear * shear)));
}

// Long and short wavelengths trade sides as the fold turns. Their shared neutral
// interval gives the projected shoulders a continuous transition through silver.
float3 WaterCausticHue(float3 focus, out float peak, out float common)
{
    peak = max(.001, max(focus.r, focus.b));
    float balance = (focus.r - focus.b) / peak;
    common = min(focus.r, focus.b);
    float middle = saturate((focus.g - common) / peak);
    float3 cool = lerp(float3(.012, .30, 2.24), float3(.072, 1.08, 1.72), smoothstep(.06, .65, middle));
    float3 hue = lerp(1, float3(3.15, .78, .035), smoothstep(.045, .52, balance));
    return lerp(hue, cool, smoothstep(.045, .52, -balance));
}

float3 WaterCaustics(float3 positionWS, float3 sceneNormal, float viewPath)
{
    if (_WaterCausticsStrength <= 0) return 0;
    float depth = WaterHeight(positionWS.xz) - positionWS.y;
    Light sun = GetMainLight(TransformWorldToShadowCoord(positionWS));
    if (depth <= 0 || sun.direction.y <= 0) return 0;
    float3 ray = refract(-sun.direction, float3(0, 1, 0), 1.0 / 1.334);
    float incidence = saturate(dot(sceneNormal, -ray));
    float2 sourceXZ = positionWS.xz + depth * ray.xz / ray.y;
    // These receivers come from scene depth. URP Forward's per-object distanceAttenuation is a
    // light-culling flag for the draw, which has no receiver mesh on the fullscreen composite.
    float light = incidence * WaterCausticFootprint(sourceXZ)
                * smoothstep(.23, 1, sun.shadowAttenuation);
    if (light <= 0) return 0;

    float2 uv = WaterCausticUV(sourceXZ);
    float focusDistance = .60 + depth * .99;
    float slices = smoothstep(.8, 1.7, focusDistance) + smoothstep(1.7, 3.2, focusDistance);
    float lower = min(floor(slices), 1);
    float2 dx, dy;
    WaterFocusGradients(uv, viewPath, dx, dy);
    float4 first = SAMPLE_TEXTURE2D_ARRAY_GRAD(_WaterCausticFocus, sampler_WaterCausticFocus, uv, lower, dx, dy);
    float4 second = SAMPLE_TEXTURE2D_ARRAY_GRAD(_WaterCausticFocus, sampler_WaterCausticFocus, uv, lower + 1, dx, dy);
    float4 focus = 16 * lerp(first, second, slices - lower);
    // Alpha is the single-wavelength focus. Keep its energy neutral at zero dispersion.
    float knee = focus.a - .90;
    float neutral = .5 * (knee + sqrt(knee * knee + .13)) * (.33 + .67 * smoothstep(.98, 5.4, focus.a));

    float peak, common;
    float3 hue = WaterCausticHue(focus.rgb, peak, common);

    float irradiance = .73 * peak + .27 * focus.g;
    float spectral = max(0, irradiance - .82) * (.32 + .68 * smoothstep(.95, 4.9, irradiance));
    // Only overlapping spectral bands and a focused central ray produce a hot white junction.
    float junction = smoothstep(1.05, 2.75, min(common, focus.g)) * smoothstep(2.4, 5.6, focus.a);
    float3 focused = lerp(neutral.xxx, spectral * hue + 2.12 * max(0, focus.a - 2) * junction,
                          _WaterCausticsDispersion);
    // The source-to-receiver segment loses light by wavelength before the result travels to the camera.
    float3 transmission = exp(-(depth / -ray.y) * max(0, _WaterAbsorption.rgb + _WaterDensity));
    return 1.8 * sun.color * light * focused * _WaterCausticsStrength * transmission * saturate(depth * 4);
}

float3 WaterLightReceiver(float3 scene, float3 irradiance)
{
    if (!any(irradiance > 0)) return scene;
    #if defined(UNITY_COLORSPACE_GAMMA)
        scene = SRGBToLinear(max(scene, 0));
    #endif
    // The opaque color approximates receiver reflectance in forward URP. Preserve the
    // difference between a dark lining, shaded stone, and a brightly lit pale tread.
    float3 receiver = max(scene, 0);
    scene += irradiance * saturate(.025 + .35 * sqrt(receiver) + .65 * receiver);
    #if defined(UNITY_COLORSPACE_GAMMA)
        scene = LinearToSRGB(max(scene, 0));
    #endif
    return scene;
}

// Beer-Lambert extinction operates on radiance. In a Gamma project the camera color is display-encoded.
float3 WaterTransmit(float3 sceneColor, float3 scatterColor, float distance, float startDepth, float endDepth)
{
    float3 extinction = max(0, _WaterAbsorption.rgb + _WaterDensity);
    float3 opticalDepth = extinction * distance;
    float3 transmission = exp(-opticalDepth);
    #if defined(UNITY_COLORSPACE_GAMMA)
        sceneColor = SRGBToLinear(max(sceneColor, 0));
        scatterColor = SRGBToLinear(max(scatterColor, 0));
    #endif
    float3 scatterWeight = 1 - transmission;
    if (_WaterDepthDependentScattering > 0 && distance > .0001)
    {
        // Skylight reaching a point at depth h is attenuated by exp(-extinction*h).
        // Integrate that source along this straight segment, including extinction
        // back to the viewer. For a ray straight up, both path lengths sum to a constant.
        float slope = 1 + (endDepth - startDepth) / distance;
        float3 integrated = slope > .001 ? (1 - exp(-opticalDepth * slope)) / max(slope, .001) : opticalDepth;
        scatterWeight = exp(-extinction * startDepth) * integrated;
    }
    float3 color = sceneColor * transmission + scatterColor * scatterWeight;
    #if defined(UNITY_COLORSPACE_GAMMA)
        color = LinearToSRGB(max(color, 0));
    #endif
    return color;
}

float3 WaterReceiverNormal(float3 positionWS)
{
    float3 n = SafeNormalize(cross(ddy(positionWS), ddx(positionWS)));
    return dot(n, GetWorldSpaceViewDir(positionWS)) < 0 ? -n : n;
}

float2 WaterRippleSlope(float2 p, float time)
{
    // Fade detail smaller than a pixel at grazing angles. The long waves remain geometric.
    float footprint = max(length(ddx(p)), length(ddy(p)));
    float2 warp = .20 * float2(sin(dot(p, float2(1.7, 2.5)) + time * .9),
                               sin(dot(p, float2(-2.4, 1.1)) - time * 1.3));
    p += warp;
    float2 slope = float2(.82, .57) * sin(dot(p, float2(7.1, 5.0)) - time * 2.1);
    slope += float2(-.41, .74) * sin(dot(p, float2(-6.8, 12.2)) + time * 2.6);
    float2 fine = float2(.50, -.31) * sin(dot(p, float2(23.4, -14.5)) - time * 3.7);
    fine += float2(.12, .31) * sin(dot(p, float2(12.7, 32.1)) - time * 4.3);
    // Short, crossing ripples arrive in patches. Fade each direction independently when its
    // phase spans half a cycle per pixel, so the near reflections break up without distant shimmer.
    float2 capillaryPhase = float2(dot(p, float2(61, 38)), dot(p, float2(47, -114)));
    float2 capillaryFilter = 1 - smoothstep(.9, 3.0, fwidth(capillaryPhase));
    float2 capillary = sin(capillaryPhase + time * float2(-8.2, 11.4)) * capillaryFilter;
    float envelope = .64 + .36 * sin(dot(p, float2(3.1, -2.3)) - time * .8);
    float2 shortSlope = envelope * (float2(.17, .106) * capillary.x + float2(.046, -.112) * capillary.y);
    return slope * (1 - smoothstep(.07, .28, footprint)) + fine * (1 - smoothstep(.025, .11, footprint)) + shortSlope;
}

#endif
