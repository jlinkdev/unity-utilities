#ifndef JLINK_EYE_SURFACE_INCLUDED
#define JLINK_EYE_SURFACE_INCLUDED

CBUFFER_START(UnityPerMaterial)
float4 _Radii, _Form, _Markings, _Pupil, _Facets;
float4 _HumanIris, _HumanPatternSeed, _HumanPatternTraits, _HumanPatternMorphology;
float4 _IrisColor, _AccentColor, _ScleraColor, _FacetColor;
float _Dilation, _EyeSeed, _HumanPatternCached;
CBUFFER_END
TEXTURE2D(_StromaMap);
SAMPLER(sampler_StromaMap);
TEXTURE2D(_HumanPatternMap);
SAMPLER(sampler_HumanPatternMap);
#include "HumanIrisPattern.hlsl"

// The corneal cap is joined to the globe with zero slope at the limbus.
void EyeGeometry(float3 sphere, out float3 positionOS, out float3 normalOS)
{
    float iris2 = _Form.x * _Form.x;
    float cap = sphere.z > 0 ? saturate(1 - dot(sphere.xy, sphere.xy) / iris2) : 0;
    float lift = _Form.y * 0.16;
    positionOS = (sphere + float3(0, 0, lift * cap * cap)) * _Radii.xyz;
    float slope = 4 * lift * cap * sphere.z / iris2;
    normalOS = normalize(float3(sphere.xy * (1 + slope), sphere.z) / _Radii.xyz);
}

float EyeHash(float x)
{
    float h = frac(x * 0.1031);
    h *= h + 33.33;
    return frac(h * (h + h));
}

float EyeHash2(float2 p)
{
    float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

float EyeNoise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    return lerp(lerp(EyeHash2(i), EyeHash2(i + float2(1, 0)), f.x),
                lerp(EyeHash2(i + float2(0, 1)), EyeHash2(i + 1), f.x), f.y);
}

// Integral lane counts and wrapped IDs make the angular noise continuous at the seam.
float Lane(float turn, float count, float phase)
{
    float x = frac(turn) * count;
    float index = floor(x), f = frac(x);
    float next = index + 1 >= count ? 0 : index + 1;
    return lerp(EyeHash(index + phase), EyeHash(next + phase), f * f * (3 - 2 * f));
}

// Integrate a thin stroke over a pixel. Derivatives of the unwrapped coordinates
// keep sector boundaries from printing a dotted seam on the sclera.
float VesselStroke(float offset, float radius, float footprint)
{
    float halfPixel = 0.5 * footprint;
    return saturate((min(offset + halfPixel, radius) - max(offset - halfPixel, -radius)) / footprint);
}

float VeinBranches(float turn, float polar, float limbus, float count, float seed)
{
    float lane = frac(turn) * count;
    float x = frac(lane) - 0.5;
    float id = floor(lane) + seed * 387;
    float a = EyeHash(id), b = EyeHash(id + 27.3), c = EyeHash(id + 81.7);
    float end = limbus + 0.028 + 0.145 * a;
    float t = polar - end;
    float path = (b - 0.5) * 0.22 + 0.105 * sin(t * (16 + 13 * a) + 19 * b);
    path += 0.045 * sin(t * 44 + c * 17) + 0.018 * sin(t * 90 + b * 23);
    float dx = abs(ddx(turn)), dy = abs(ddy(turn));
    float pixel = max(0.002, (min(dx, 1 - dx) + min(dy, 1 - dy)) * count + 3 * fwidth(polar));
    float growth = smoothstep(0.0, 0.16, t);
    float width = lerp(0.001, 0.011 + 0.004 * c, growth);
    float trunk = VesselStroke(x - path, width, pixel) * growth;

    // Two daughters join the trunk continuously and fade toward different tips.
    float signX = b > 0.5 ? 1 : -1;
    float junction = 0.11 + 0.13 * b;
    float u = saturate((junction - t) / (0.09 + 0.10 * c));
    float offset = u * (0.20 + 0.10 * a) + sin(u * PI) * 0.040 * sin(u * 8 + b * 9);
    float mask = (1 - smoothstep(0.80, 1, u)) * (1 - smoothstep(junction, junction + 0.012, t));
    float first = VesselStroke(x - path - signX * offset, (1 - u) * 0.0075, pixel) * mask;
    float otherJunction = junction + 0.075 + 0.07 * c;
    float v = saturate((otherJunction - t) / (0.11 + 0.09 * a));
    float otherOffset = v * (0.19 + 0.11 * c) + 0.034 * sin(v * PI) * sin(v * 8 + a * 7);
    float otherMask = (1 - smoothstep(0.76, 1, v)) * (1 - smoothstep(otherJunction, otherJunction + 0.012, t));
    float second = VesselStroke(x - path + signX * otherOffset, (1 - v) * 0.007, pixel) * otherMask;
    return max(trunk, max(first, second) * 0.78) * (0.60 + 0.40 * c);
}

float CapillaryBed(float2 chart, float seed)
{
    float2 p = chart * 16;
    p += 0.85 * (float2(EyeNoise(p * 0.64 + seed), EyeNoise(p * 0.71 - seed)) - 0.5);
    p += 0.24 * sin(p.yx * 2.73 + p * 0.67 + seed) + 0.095 * sin(p * 4.7 - p.yx * 3.2);
    float2 cell = floor(p), f = frac(p);
    float nearest = 8, second = 8;
    [unroll] for (int y = -1; y <= 1; y++)
    {
        [unroll] for (int x = -1; x <= 1; x++)
        {
            float2 neighbor = float2(x, y), id = cell + neighbor;
            float2 site = 0.12 + 0.76 * float2(EyeHash2(id + seed), EyeHash2(id - seed + 43));
            float2 gap = neighbor + site - f;
            float distance2 = dot(gap, gap);
            second = min(second, max(nearest, distance2));
            nearest = min(nearest, distance2);
        }
    }
    float edge = sqrt(second) - sqrt(nearest);
    float pixel = max(0.003, length(fwidth(p)) * 0.65);
    float coverage = saturate(1 - edge / (0.012 + pixel)) * min(1, 0.038 / pixel);
    return coverage * smoothstep(0.37, 0.72, EyeNoise(p * 0.64 + seed + 7));
}

float3 Sclera(float3 sphere, float turn)
{
    float polar = acos(clamp(sphere.z, -1.0, 1.0)) / PI;
    float seed = _EyeSeed * 71;
    float tint = EyeNoise(sphere.xy * 7.0 + sphere.z * float2(2.3, 5.2) + seed);
    float tissue = EyeNoise(sphere.yz * 31 + sphere.x * 9 + seed);
    float limbus = asin(_Form.x) / PI;
    float vessels = VeinBranches(turn, polar, limbus, 18, _EyeSeed)
                  + 0.56 * VeinBranches(turn + 0.216, polar, limbus, 14, _EyeSeed * 0.7 + 0.1);
    float2 chart = sphere.xy / (1 + 0.55 * abs(sphere.z)) + float2(sphere.z * 0.17, seed);
    vessels += 0.79 * CapillaryBed(chart, seed) * smoothstep(limbus + 0.015, limbus + 0.15, polar);
    vessels *= 1 - smoothstep(0.87, 0.99, polar);
    float density = saturate(_Markings.w);
    float blush = density * (0.22 + 0.98 * tint) * lerp(0.65, 1.25, smoothstep(limbus, limbus + 0.22, polar));
    float3 warm = lerp(1, float3(1.05, 0.70, 0.66), blush);
    float3 flesh = _ScleraColor.rgb * warm * (0.87 + 0.085 * tissue + 0.12 * tint);
    return lerp(flesh, flesh * float3(0.83, 0.18, 0.085), saturate(vessels * density * 1.70));
}

// Blend the dimensions and curvature of a single outline so different endpoints
// retain a connected pupil throughout the dilation cycle.
float Aperture(float2 uv, float radius, float turn)
{
    float3 types = float3(1, 2, 3); // vertical slit, W and star
    float3 closed = saturate(1 - abs(types - _Form.w));
    float3 open = saturate(1 - abs(types - _Pupil.w));
    float d = saturate(_Dilation);
    float3 linearTraits = lerp(closed, open, d);
    float3 curvedTraits = lerp(closed, open, d * d);
    float width = max(0.012, radius * (1 - 0.60 * linearTraits.x) + (0.89 - radius) * curvedTraits.y);
    float height = max(0.015, radius * (1 - 0.38 * linearTraits.y) + (0.76 - radius) * curvedTraits.x);
    float x = uv.x / width;
    float bend = 0.15 * cos(TWO_PI * x) * curvedTraits.y;
    float y = (uv.y - bend) / height;
    float ellipse = (sqrt(x * x + y * y + 0.7 * linearTraits.x * abs(x * y)) - 1) * min(width, height);
    float lobe = pow(abs(cos(turn * 2 * TWO_PI)), 7);
    float starOffset = lerp(-0.44 * radius, min(0.94 - radius, 0.38), lobe);
    return ellipse - starOffset * curvedTraits.z;
}

float2 RefractedIrisUV(float3 sphere, float3 surfacePosition, float3 surfaceNormal, float3 viewOS)
{
    // Trace from the raised cornea to the recessed iris, in ellipsoid-local coordinates.
    float3 ray = refract(-viewOS, normalize(surfaceNormal * _Radii.xyz), 1.0 / 1.376);
    float limbusZ = sqrt(saturate(1 - _Form.x * _Form.x));
    float depth = max(0, surfacePosition.z / _Radii.z - max(0.49, limbusZ));
    float travel = depth * lerp(0.52, 1, _Form.y) / max(0.24, -ray.z);
    return (sphere.xy + ray.xy * min(0.55, travel)) / _Form.x;
}

float2 HumanCorneaUV(float3 sphere, float3 surfacePosition, float3 coatNormal, float3 view, out float2 tissueRay)
{
    // Separate the thin corneal shell from the aqueous chamber. Travel is measured
    // in object units so changing globe proportions preserves the interface angles.
    float3 incoming = -normalize(view * _Radii.xyz);
    float3 cornealRay = refract(incoming, coatNormal, 1.0 / 1.376);
    float thickness = 0.044 * min(_Radii.x, _Radii.z);
    float3 innerPosition = surfacePosition + cornealRay * thickness / max(0.32, -dot(cornealRay, coatNormal));
    float2 innerXY = innerPosition.xy / _Radii.xy;
    float3 innerGlobe = normalize(float3(innerXY, sqrt(saturate(1 - dot(innerXY, innerXY)))));
    float3 ignored, innerNormal;
    EyeGeometry(innerGlobe, ignored, innerNormal);
    float3 chamberRay = refract(cornealRay, innerNormal, 1.376 / 1.336);
    tissueRay = chamberRay.xy * _Radii.z / (_Form.x * _Radii.xy * max(0.18, -chamberRay.z));
    float radial2 = dot(sphere.xy, sphere.xy) / (_Form.x * _Form.x);
    float limbusZ = sqrt(saturate(1 - _Form.x * _Form.x));
    // A human-sized aperture retains an anterior chamber even when its diameter is
    // narrowed. The peripheral stroma meets the chamber angle, with a shallow bow
    // toward the clear cornea as the pupil opens.
    float chamberDepth = min(0.23, 0.47 * _Form.x);
    float centralPlane = min(max(0.49, limbusZ), 1 + 0.16 * _Form.y - 0.044 - chamberDepth);
    float irisZ = centralPlane + saturate(1 - radial2) * (0.010 + 0.021 * _Dilation);
    float travel = max(0, innerPosition.z - irisZ * _Radii.z) / max(0.18, -chamberRay.z);
    float2 hit = innerPosition.xy + chamberRay.xy * min(0.75 * _Radii.z, travel);
    return hit / (_Radii.xy * _Form.x);
}

// Constant-area annuli provide a monotone inverse deformation. Real recordings show
// that the pupillary tissue stretches more than the ciliary tissue during constriction.
float HumanRestTissue(float r, float pupil, float reference)
{
    float a = min(pupil, 0.995), b = min(reference, 0.995);
    float enclosed = saturate((r * r - a * a) / max(0.001, 1 - a * a));
    return (sqrt(b * b + enclosed * (1 - b * b)) - b) / (1 - b);
}

float4 SampleHumanIrisPattern(float2 chart, float2 dx, float2 dy)
{
    [branch] if (_HumanPatternCached > 0.5)
        return SAMPLE_TEXTURE2D_GRAD(_HumanPatternMap, sampler_HumanPatternMap, chart, dx, dy);
    return GenerateHumanIrisPattern(chart.x, chart.y, _HumanPatternSeed, _HumanPatternTraits, _HumanPatternMorphology);
}

float HumanPigmentSpot(float turn, float tissue, float seed)
{
    float cell = frac(turn + _HumanPatternSeed.z * 0.37) * 12;
    float id = floor(cell) + seed;
    float chance = EyeHash(id + 28);
    float show = smoothstep(1 - _Markings.y, 1.09 - _Markings.y, chance);
    float x = frac(cell) - lerp(0.23, 0.77, EyeHash(id));
    float y = tissue - lerp(0.13, 0.87, EyeHash(id + 71));
    float width = lerp(0.025, 0.070, EyeHash(id + 183));
    float2 p = float2((x + 0.55 * y) / width, y / (width * 0.43));
    return (1 - smoothstep(0.53, 1.22, length(p))) * show;
}

float3 HumanIris(float2 uv, float2 tissueRay, out float3 glow, out float relief)
{
    float r = length(uv);
    float turn = atan2(uv.y, uv.x + 1e-7) / TWO_PI;
    float seed = 19 + _HumanPatternSeed.w * 357;
    float pupilRadius = lerp(_Pupil.x, _Pupil.y, saturate(_Dilation));
    float aperture = Aperture(uv, pupilRadius, turn);
    float roundness = lerp(saturate(1 - _Form.w), saturate(1 - _Pupil.w), _Dilation);
    float restPupil = lerp(_Pupil.x, _Pupil.y, 0.48);
    float innerRadius = lerp(min(0.09, pupilRadius), pupilRadius, roundness);
    float restRadius = lerp(min(0.09, restPupil), restPupil, roundness);
    float tissue = HumanRestTissue(r, innerRadius, restRadius);
    float sector = Lane(turn, 8, seed);
    float2 chart = float2(turn, tissue);
    float2 dx = ddx(chart), dy = ddy(chart);
    dx.x -= round(dx.x);
    dy.x -= round(dy.x);
    float4 structure = SampleHumanIrisPattern(chart, dx, dy);

    float collarDistance = tissue - HumanIrisCollarRadius(turn, _HumanPatternSeed, _HumanPatternTraits, _HumanPatternMorphology);
    float lateral = Lane(turn, 15, seed + 39);
    float pigment = saturate(0.75 * structure.b + 0.25 * sector);
    // Intact tissue is encoded by byte 128. The two ranges survive mip filtering,
    // including the soft flanks of a short or intermittent peripheral fold.
    const float neutral = 128.0 / 255.0;
    float cryptMap = saturate((structure.a - neutral) / (1 - neutral));
    float furrowMap = saturate((neutral - structure.a) / neutral);
    float cavity = cryptMap;
    float crypt = cavity * _HumanIris.x;
    float support = saturate(structure.g - 0.24 * crypt);
    float fiber = structure.r - 0.5;

    // The field color sets the diffuse stroma, and the accent sets the color of
    // localized pigment. Derive their relative loading from the artist's colors.
    const float3 luminance = float3(0.2126, 0.7152, 0.0722);
    float3 fieldTint = sqrt(max(0, _IrisColor.rgb));
    float3 accentTint = sqrt(max(0, _AccentColor.rgb));
    float fieldValue = dot(fieldTint, luminance);
    float loading = saturate((0.53 - fieldValue) * 1.50
                  + max(0, fieldTint.r - fieldTint.b) * 0.85
                  + max(0, fieldTint.g - fieldTint.b) * 0.27);
    float warmBias = min(fieldTint.r - fieldTint.b, 1.8 * (fieldTint.g - fieldTint.b));
    float warmLoad = loading * smoothstep(0.06, 0.55, warmBias / max(0.04, fieldValue));
    float2 tissueDirection = uv / max(0.001, r);
    float patch = EyeNoise(tissueDirection * (3.4 + 5.8 * tissue) + float2(seed * 0.21, seed * 0.37));
    float deposit = smoothstep(0.32, 0.76, 0.45 * structure.b + 0.38 * patch + 0.17 * lateral);
    // Thin patches reveal the lighter pigment bed between denser deposits.
    float thin = smoothstep(0.40, 0.73, 0.49 * (1 - patch) + 0.32 * support + 0.19 * lateral);
    // Some irises carry a diffuse central wash. In others pigment extends outward
    // in a few sectors. The person sets that tendency; the eye determines their positions.
    float concentration = smoothstep(0.10, 0.90, _HumanPatternMorphology.z);
    float sectorMask = smoothstep(0.30, 0.70, 0.67 * Lane(turn, 5, seed + 91) + 0.33 * pigment);
    float spread = 0.14 * (pigment - 0.48) + 0.10 * (sector - 0.5) + 0.13 * (_HumanPatternTraits.w - 0.5)
                 + concentration * 0.55 * (sectorMask - 0.5);
    float central = 1 - smoothstep(lerp(-0.23, -0.12, concentration), lerp(0.33, 0.22, concentration),
                                   collarDistance - spread);
    central *= lerp(0.88, 0.36 + 1.04 * sectorMask, concentration);
    float accent = saturate(0.31 * deposit * deposit + 0.42 * warmLoad * thin
                + _HumanIris.w * central * (0.19 + 1.03 * deposit));
    float3 pigmentTint = lerp(fieldTint, accentTint, accent);

    // Longer paths through pigmented tissue remove more short-wavelength light.
    float pathDelta = (deposit - 0.47) * (0.38 + 0.55 * loading) + 0.22 * (structure.b - 0.5);
    float warmDepth = warmLoad * loading * (0.62 + 0.66 * deposit);
    float3 transmission = exp2(warmLoad * (thin - 0.36) * 0.95
                             - pathDelta * float3(0.78, 1.27, 1.83)
                             - warmDepth * float3(0.0, 0.90, 1.95));
    float3 bed = pigmentTint * pigmentTint * transmission * (0.86 - 0.15 * loading);
    float3 collagen = lerp(fieldTint, fieldValue.xxx, 0.37 * (1 - 0.78 * warmLoad));
    float3 scatter = collagen * collagen * float3(0.95, 1.01, 1.10) * (1.48 - 0.32 * loading);
    float outside = smoothstep(0.06, 0.54, tissue);
    float exposed = smoothstep(0.24, 0.75, support + 0.29 * fiber);
    float scattering = (0.13 + 0.34 * exposed * _Markings.x) * (1 - 0.73 * loading)
                     * (1 - 0.64 * deposit) * (0.76 + 0.24 * outside);
    float reliefScale = lerp(0.72, 1.33, smoothstep(0.1, 0.9, _HumanPatternMorphology.w));
    float column = (support - 0.47) * (1.03 + 0.24 * outside) * reliefScale + fiber * (0.26 + 0.20 * outside);
    float shade = clamp(1 + _Markings.x * column * (1 - 0.35 * loading) - 0.24 * crypt, 0.28, 1.65);
    float3 albedo = (bed + scatter * scattering) * (shade * shade);
    if (crypt > 0.002)
    {
        // A crypt exposes deeper tissue. Its opening stays on the anterior surface;
        // only the fibers beneath it move along the ray transmitted by the cornea.
        float2 shift = tissueRay * (0.019 * _HumanIris.x);
        shift *= min(1, 0.035 / max(0.0001, length(shift)));
        float angularShift = dot(shift, float2(-uv.y, uv.x)) / (TWO_PI * max(0.012, r * r));
        float radialShift = HumanRestTissue(length(uv + shift), innerRadius, restRadius) - tissue;
        float2 floorUV = float2(turn + 0.037 + angularShift, saturate(tissue + radialShift));
        float2 floorTissue = SampleHumanIrisPattern(floorUV, dx, dy).rg;
        float floorShade = clamp(0.60 + 0.82 * (floorTissue.g - 0.46) + 0.35 * (floorTissue.r - 0.50), 0.23, 0.92);
        float3 deepStroma = (bed * (0.91 - 0.15 * loading)
                            + scatter * (0.08 + 0.11 * exposed) * (1 - 0.67 * warmLoad)) * floorShade;
        albedo = lerp(albedo, deepStroma, smoothstep(0.02, 0.83, cavity) * _HumanIris.x);
    }
    float crest = exp2(-abs(collarDistance) * 24) * smoothstep(0.10, 0.71, lateral + 0.20 * support);
    float border = _HumanIris.z * crest * (0.55 + 0.45 * structure.r) * (1 - 0.80 * cavity);
    albedo *= 1 + 0.19 * border;
    albedo += scatter * border * 0.12;
    float fold = furrowMap * _HumanIris.y * (0.57 + 0.43 * _Dilation);
    albedo *= 1 - lerp(0.28, 0.76, _HumanPatternTraits.z) * fold;
    float spot = HumanPigmentSpot(turn, tissue, seed);
    albedo = lerp(albedo, bed * float3(0.29, 0.19, 0.13), spot * 0.83);
    float rim = smoothstep(0.83 + 0.04 * pigment, 1.015, r);
    albedo = lerp(albedo, dot(albedo, luminance).xxx, 0.25 * rim * _Markings.z * (1 - warmLoad));
    albedo *= 1 - 0.81 * _Markings.z * rim;

    // A scalloped pigmented epithelial rim borders the aperture, inside the collarette.
    float edgeNoise = Lane(turn, 79, seed + 331);
    float ruffWidth = 0.018 + 0.014 * edgeNoise;
    float ruff = 1 - smoothstep(ruffWidth * 0.46, ruffWidth * 1.38, aperture);
    albedo = lerp(albedo, bed * (0.075 + 0.055 * edgeNoise), ruff * 0.91);
    float aa = clamp(fwidth(aperture), 0.0012, 0.03);
    float pupil = 1 - smoothstep(-aa, aa, aperture + (edgeNoise - 0.5) * 0.004);
    relief = (_Markings.x * (0.015 * support * reliefScale * (0.67 + 0.33 * outside) + 0.0011 * fiber)
             + 0.009 * border - 0.007 * crypt - 0.004 * fold)
             * smoothstep(0.012, 0.065, aperture) * (1 - rim);
    glow = _AccentColor.rgb * _Pupil.z * (4.6 * exp(-abs(aperture) * 64) + 0.08 * max(0, fiber) * (1 - pupil));
    return lerp(albedo, float3(0.0013, 0.0010, 0.0011), pupil);
}

float3 Iris(float2 uv, out float3 glow, out float relief)
{
    float r = length(uv);
    float turn = atan2(uv.y, uv.x + 1e-7) / TWO_PI;
    float seed = 10 + _EyeSeed * 371;
    float radius = lerp(_Pupil.x, _Pupil.y, saturate(_Dilation));
    float aperture = Aperture(uv, radius, turn);
    float baseRadius = lerp(min(0.095, radius), radius,
        lerp(saturate(1 - _Form.w), saturate(1 - _Pupil.w), _Dilation));
    float tissue = (r - baseRadius) / max(0.03, 1 - baseRadius);
    float twist = (Lane(turn, 11, seed) - 0.5) * 0.033 + (Lane(turn, 28, seed + 12) - 0.5) * 0.012;
    float radialWarp = 0.055 * sin(TWO_PI * turn * 5 + seed + 1.2 * sin(TWO_PI * turn * 3));
    float2 sampleUV = float2(turn + _EyeSeed + twist * sin(4.5 * tissue + seed),
                            0.09 + 0.42 * _EyeSeed + 0.30 * saturate(tissue + radialWarp * sin(PI * saturate(tissue))));
    // Explicit angular derivatives prevent the longitude seam from selecting the coarsest mip.
    float2 du = ddx(sampleUV), dv = ddy(sampleUV);
    du.x -= round(du.x);
    dv.x -= round(dv.x);
    float3 stroma = SAMPLE_TEXTURE2D_GRAD(_StromaMap, sampler_StromaMap, sampleUV, du * 0.82, dv * 0.82).rgb;
    float strand = stroma.r, scaffold = stroma.g, pigment = stroma.b;
    float broad = Lane(turn + twist * 0.3, 23, seed + 8);
    float teeth = 1 - abs(frac((turn + twist) * 39 + seed) * 2 - 1);
    float collaretteRadius = 0.18 + 0.13 * broad + 0.14 * teeth * (0.37 + 0.63 * pigment);
    float collarDistance = tissue - collaretteRadius;
    float collarette = exp(-abs(collarDistance) * 28) * (0.3 + 0.7 * scaffold);
    float inner = 1 - smoothstep(-0.075, 0.14, collarDistance + (0.5 - pigment) * 0.11);
    float3 bed = lerp(_IrisColor.rgb, _AccentColor.rgb, inner * (0.52 + 0.39 * pigment));
    float3 paleFiber = lerp(sqrt(max(_IrisColor.rgb, 0)), sqrt(max(_AccentColor.rgb, 0)), inner * 0.82 + 0.14);
    // Deep pigment lies below the bright woven stroma. Crypts expose patches of the dark bed.
    float crypt = (1 - smoothstep(0.08, 0.37, scaffold)) * (0.32 + 0.68 * exp(-abs(collarDistance) * 6));
    float bundles = smoothstep(0.23, 0.79, scaffold) * (0.36 + 0.42 * pigment);
    // Individually spaced long cords bifurcate through the woven microstructure.
    float sway = 0.012 * sin(tissue * 7 + seed + 5 * broad) + 0.006 * sin(tissue * 13 + 8 * broad);
    float lane = frac(turn + _EyeSeed + sway + 0.012 * (pigment - 0.5)) * 53;
    float cordID = floor(lane);
    float cordSeed = EyeHash(cordID + seed);
    float secondSeed = EyeHash(cordID + seed + 82);
    float center = lerp(0.41, 0.59, cordSeed) + 0.14 * sin(tissue * 10 + cordSeed * 17)
                 + 0.06 * sin(tissue * 21 + secondSeed * 9);
    float delta = frac(lane) - center;
    float width = (0.044 + 0.135 * cordSeed * cordSeed) * (0.72 + 0.46 * scaffold);
    float cord = 1 - smoothstep(width * 0.2, width * 1.8, abs(delta));
    // The two sides join at unequal distances from the pupil, making elongated crypts.
    float forkT = saturate((tissue - 0.27 * secondSeed) / (0.40 + 0.51 * cordSeed));
    float split = (0.19 + 0.19 * secondSeed) * sin(PI * forkT);
    float daughter = (1 - smoothstep(0.025, 0.115 + 0.045 * secondSeed, abs(delta + split)))
                   * sin(PI * forkT) * (0.4 + 0.6 * pigment);
    float cordLight = 0.48 + 0.48 * smoothstep(0.14, 0.77, scaffold + 0.21 * secondSeed);
    float ribbons = max(cord, 0.76 * daughter) * cordLight;
    float threads = ribbons + smoothstep(0.10, 0.72, strand) * (0.12 + 0.29 * scaffold);
    float3 iris = bed * (0.58 + 0.40 * pigment);
    float3 weave = bed * (0.45 + 0.34 * pigment + 0.23 * scaffold) * (1 - 0.46 * crypt);
    weave += paleFiber * (0.62 * threads + 0.32 * bundles + 0.24 * collarette);
    weave += _AccentColor.rgb * (0.53 * collarette + 0.23 * inner * threads);
    iris = lerp(iris, weave, saturate(_Markings.x));
    float fleck = smoothstep(0.75, 0.93, EyeNoise(uv * 52 + seed)) * smoothstep(0.37, 0.68, pigment);
    iris += paleFiber * fleck * _Markings.y * 0.15;
    float rim = smoothstep(0.81 + 0.05 * pigment, 1.02, r);
    iris *= 1 - _Markings.z * 0.87 * rim;
    float aa = clamp(fwidth(aperture), 0.0018, 0.035);
    float ruff = (strand - 0.48) * 0.006 * _Markings.x;
    float pupil = 1 - smoothstep(-aa, aa, aperture + ruff);
    iris *= 1 - 0.38 * (1 - smoothstep(0.0, 0.057, aperture)) * _Markings.x;
    float edgeGlow = exp(-abs(aperture) * 64);
    glow = _AccentColor.rgb * _Pupil.z * (4.6 * edgeGlow + 0.13 * threads * (1 - pupil));
    relief = (_Markings.x * (0.002 * ribbons + 0.006 * scaffold + 0.007 * collarette - 0.005 * crypt))
           * smoothstep(0, 0.05, aperture) * (1 - rim);
    float3 darkPupil = float3(0.0015, 0.0011, 0.0017);
    return lerp(iris, darkPupil, pupil);
}

float2 IrisSlope(float2 uv, float height)
{
    float2 dx = ddx(uv), dy = ddy(uv);
    float determinant = dx.x * dy.y - dx.y * dy.x;
    float2 gradient = float2(dy.y * ddx(height) - dx.y * ddy(height), dx.x * ddy(height) - dy.x * ddx(height));
    return clamp(gradient * sign(determinant) / max(1e-9, abs(determinant)), -0.75, 0.75);
}

// Rows follow latitude, with just enough lenses on each row to maintain facet size over the dome.
void Compound(float3 sphere, float3 viewWS, out float3 color, out float3 facetNormal)
{
    int rows = (int)round(lerp(64, 14, saturate(_Facets.x)));
    float spacing = PI / rows;
    float latitude = asin(clamp(sphere.y, -1.0, 1.0)) + HALF_PI;
    float longitude = frac(atan2(sphere.x, sphere.z + 1e-7) / TWO_PI);
    int middle = min(rows - 1, (int)floor(latitude / spacing));
    float best = 100, second = 100, cellID = 0;
    float3 center = sphere;
    [unroll] for (int rowOffset = -1; rowOffset <= 1; rowOffset++)
    {
        int row = middle + rowOffset;
        if (row < 0 || row >= rows) continue;
        float lat = (row + 0.5) * spacing - HALF_PI;
        float sinLat, cosLat;
        sincos(lat, sinLat, cosLat);
        float columns = max(1, round(TWO_PI * cosLat * 0.866 / spacing));
        float shift = frac(row * 0.5);
        float middleColumn = round(longitude * columns - shift);
        [unroll] for (int col = -1; col <= 1; col++)
        {
            float u = frac((middleColumn + col + shift) / columns);
            float sine, cosine;
            sincos(u * TWO_PI, sine, cosine);
            float3 candidate = float3(sine * cosLat, sinLat, cosine * cosLat);
            float3 delta = candidate - sphere;
            float distance2 = dot(delta, delta);
            if (distance2 < best)
            {
                second = best;
                best = distance2;
                center = candidate;
                cellID = row * 271 + round(u * columns);
            }
            else second = min(second, distance2);
        }
    }
    float border = (sqrt(second) - sqrt(best)) / spacing;
    float glass = smoothstep(0.012, 0.09 + min(fwidth(border) * 0.65, 0.13), border);
    float variation = EyeHash(cellID + _EyeSeed * 511);
    color = lerp(_FacetColor.rgb, _AccentColor.rgb, 0.36 * variation + 0.14 * (sphere.y + 1));
    color *= (0.56 + 0.68 * variation) * lerp(0.18, 1.0, glass);
    float3 lensAxis = TransformObjectToWorldNormal(normalize(center / _Radii.xyz));
    float pseudopupil = smoothstep(0.927, 0.994, dot(lensAxis, viewWS)) * _Facets.z;
    color *= lerp(1, 0.035, pseudopupil);
    facetNormal = normalize(lerp(center, sphere, lerp(1.1, 4.8, _Facets.y)));
}
#endif
