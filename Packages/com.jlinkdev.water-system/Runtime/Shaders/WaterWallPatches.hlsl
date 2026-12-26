#ifndef JLINKDEV_WATER_WALL_PATCHES_INCLUDED
#define JLINKDEV_WATER_WALL_PATCHES_INCLUDED

int _WaterWallMode, _WaterWallPatchCount;
// xyz are the world center and unit axes. The w channels carry strength and half-extents.
float4 _WaterWallPatchCenter[8], _WaterWallPatchRight[8], _WaterWallPatchUp[8], _WaterWallPatchNormal[8];
float4 _WaterWallPatchStyle[8]; // pattern span in metres, speed, phase, edge softness

float WaterWallFoldEnergy(float focus)
{
    // Dim folds taper away while the narrow, high-focus parts can catch the sun.
    return .65 * smoothstep(.80, 3.15, focus) + .38 * max(0, focus - 1.45)
           + .54 * max(0, focus - 3.3);
}

float3 WaterWallFold(float middle, float warm, float cool)
{
    float neutral = WaterWallFoldEnergy(middle);
    float peak, common;
    float3 hue = WaterCausticHue(float3(warm, middle, cool), peak, common);
    // Adjacent wavelengths soften the warm edge toward gold and the cool edge toward aqua.
    hue.g += .22 * max(0, hue.r - hue.g) + .14 * max(0, hue.b - hue.g);
    float spectral = WaterWallFoldEnergy(.76 * peak + .24 * middle);
    // A narrow colored fringe sits beside a stronger achromatic crest. Short-wave
    // light on the dry receiver is a faint counterpoint to the longer golden shoulder.
    float balance = (warm - cool) / peak;
    float chroma = lerp(.46, .88, smoothstep(-.08, .28, balance)) * smoothstep(.9, 2.5, peak);
    chroma *= 1 - .80 * smoothstep(2.4, 5.3, min(middle, common));
    float3 colored = spectral * lerp(1, hue, chroma);
    return lerp(neutral.xxx, colored, .73 * _WaterCausticsDispersion);
}

float3 WaterWallPatchLight(float3 positionWS, float3 normalWS)
{
    float3 dx = ddx(positionWS), dy = ddy(positionWS);
    float3 light = 0;
    [loop] for (int i = 0; i < min(_WaterWallPatchCount, 8); ++i)
    {
        float4 right = _WaterWallPatchRight[i], up = _WaterWallPatchUp[i], forward = _WaterWallPatchNormal[i];
        float4 center = _WaterWallPatchCenter[i], style = _WaterWallPatchStyle[i];
        float3 offset = positionWS - center.xyz;
        float2 plane = float2(dot(offset, right.xyz), dot(offset, up.xyz));
        float2 p = plane / max(.001, float2(right.w, up.w));
        float depth = abs(dot(offset, forward.xyz)) / max(.001, forward.w);
        float facing = smoothstep(.35, .85, dot(normalWS, forward.xyz));
        if (any(abs(p) >= 1) || depth >= 1 || facing <= 0) continue;

        // The envelope is fixed to the wall, with irregular edges and negative space
        // between patches. Moving water changes the folds inside that envelope.
        float phase = style.z;
        float rim = .86 + .08 * sin(dot(p, float2(3.2, 2.1)) + phase)
                        + .06 * cos(dot(p, float2(-1.7, 4.1)) - phase);
        float mask = 1 - smoothstep(1 - max(.001, saturate(style.w)), 1, length(p) / rim);
        mask *= facing * (1 - smoothstep(.65, 1, depth));
        if (mask <= 0) continue;

        float span = max(.01, style.x);
        // Align the main crease direction in the focus map with the patch's local X axis.
        float2 scale = float2(.65, 1.05) / span;
        float2 axis = float2(.824, -.566);
        float2 uv = plane.x * scale.x * axis + plane.y * scale.y * float2(-axis.y, axis.x);
        uv += frac(phase * float2(.618034, .414214));
        float t = _WaterTime * style.y;
        float a = 2 * PI * dot(uv, float2(.72, .31)) + .57 * t + phase;
        float b = 2 * PI * dot(uv, float2(-.36, .83)) - .43 * t;
        float2 bent = uv + .048 * float2(sin(b), cos(a)) + .021 * float2(cos(a - b), sin(a + b));

        // The narrower spectrum on dry stone uses three nearby samples of the
        // central-wavelength fold in alpha. They follow the same animated thread.
        float2 dxUV = float2(dot(dx, right.xyz), dot(dx, up.xyz)) * scale;
        float2 dyUV = float2(dot(dy, right.xyz), dot(dy, up.xyz)) * scale;
        float pixelMip = .5 * log2(max(1, 384 * 384 * max(dot(dxUV, dxUV), dot(dyUV, dyUV))));
        float mip = max(pixelMip + .25, 1.5);
        float2 split = .0073 * float2(.85 + .2 * sin(b), .45 + .24 * cos(a)) * _WaterCausticsDispersion;
        float middle = 16 * SAMPLE_TEXTURE2D_ARRAY_LOD(_WaterCausticFocus, sampler_WaterCausticFocus, bent, 1, mip).a;
        float warm = 16 * SAMPLE_TEXTURE2D_ARRAY_LOD(_WaterCausticFocus, sampler_WaterCausticFocus, bent + split, 1, mip).a;
        float cool = 16 * SAMPLE_TEXTURE2D_ARRAY_LOD(_WaterCausticFocus, sampler_WaterCausticFocus, bent - split, 1, mip).a;
        float2 crossing = 1.31 * float2(.57 * bent.x - .82 * bent.y, .82 * bent.x + .57 * bent.y);
        crossing += float2(.31, .73) + .038 * float2(sin(a + .36 * t), cos(b - .29 * t));
        float fine = 16 * SAMPLE_TEXTURE2D_ARRAY_LOD(_WaterCausticFocus, sampler_WaterCausticFocus,
                                                     crossing, 1, max(pixelMip + .65, 1.7)).a;
        float exposure = .5 + .5 * sin(b + .68 * cos(a));
        float3 folds = WaterWallFold(middle, warm, cool) * (.68 + .38 * exposure)
                     + WaterWallFoldEnergy(fine) * (.08 + .16 * (1 - exposure));
        light += center.w * mask * folds;
    }
    if (!any(light > 0)) return 0;

    float surface = _WaterOrigin.y;
    if (all(abs(positionWS.xz - _WaterOrigin.xz) <= .5 * _WaterSize.xy))
        surface = WaterMeshHeight(positionWS.xz);
    return light * smoothstep(0, .08, positionWS.y - surface);
}

#endif
