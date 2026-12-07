#ifndef JLINK_HUMAN_IRIS_PATTERN_INCLUDED
#define JLINK_HUMAN_IRIS_PATTERN_INCLUDED

// U is one turn around the pupil. V follows the same piece of tissue from the
// pupillary margin to the limbus. This evaluator also runs in the one-time GPU bake.
uint IrisCellHash(uint cell, uint key)
{
    uint state = cell * 747796405u + key * 2891336453u + 277803737u;
    uint word = ((state >> ((state >> 28u) + 4u)) ^ state) * 277803737u;
    return (word >> 22u) ^ word;
}

float4 IrisCellRandom(uint cell, uint key)
{
    uint h = IrisCellHash(cell, key);
    return float4(h & 255u, (h >> 8u) & 255u, (h >> 16u) & 255u, h >> 24u) / 255.0;
}

float IrisGridValue(uint x, uint y, uint key)
{
    return (IrisCellHash(x + 65537u * y, key) >> 8u) / 16777216.0;
}

float IrisNoise(float u, float v, float columns, float rows, uint key)
{
    float2 p = float2(frac(u) * columns, v * rows + 32);
    uint2 cell = (uint2)floor(p);
    uint next = cell.x + 1u < (uint)columns ? cell.x + 1u : 0u;
    float2 f = frac(p);
    f = f * f * (3 - 2 * f);
    float low = lerp(IrisGridValue(cell.x, cell.y, key), IrisGridValue(next, cell.y, key), f.x);
    float high = lerp(IrisGridValue(cell.x, cell.y + 1u, key), IrisGridValue(next, cell.y + 1u, key), f.x);
    return lerp(low, high, f.y);
}

float HumanIrisCollarRadius(float u, float4 identity, float4 traits, float4 morphology)
{
    uint key = (uint)(identity.x * 16777216.0);
    float extent = smoothstep(0.06, 0.94, traits.w);
    float scalloping = smoothstep(0.14, 0.79, 0.55 * traits.w + 0.45 * morphology.w);
    float broad = IrisNoise(u, 0, 4 + floor(4 * identity.y + 2 * (1 - extent)), 1, key);
    float lobes = IrisNoise(u + identity.z, 0, 10 + floor(12 * identity.w + 8 * (1 - extent)), 1, key + 31u);
    float teeth = IrisNoise(u - identity.y, 0, 44 + floor(27 * traits.x), 1, key + 59u);
    return clamp(0.157 + 0.273 * extent + (0.054 + 0.164 * scalloping) * (broad - 0.5)
                      + (0.032 + 0.107 * scalloping) * (lobes - 0.5) + (0.016 + 0.040 * scalloping) * (teeth - 0.5),
                 0.095, 0.57);
}

float IrisRibbon(float distance, float width)
{
    float d = distance / width;
    return exp2(-1.7 * d * d);
}

// Follow a collagen bundle and two daughters. The radial positions of their
// attachments, widths, reach and winding are sampled independently for each bundle.
float IrisBundles(float u, float v, float count, uint key, float spoke, float coherence)
{
    float p = frac(u) * count;
    float baseCell = floor(p);
    float x = frac(p) - 0.5;
    float height = 0;
    [loop] for (int neighbor = -1; neighbor <= 1; ++neighbor)
    {
        float id = baseCell + neighbor;
        id = id < 0 ? id + count : (id >= count ? id - count : id);
        float4 a = IrisCellRandom((uint)id, key);
        float4 b = IrisCellRandom((uint)id, key + 71u);
        float bend = sin(6.2831853 * (a.y + v * (0.46 + 0.72 * b.w)));
        float path = 0.54 * (a.x - 0.5) + ((0.07 + 0.22 * a.z) * bend + (v - 0.5) * (b.z - 0.5) * 0.60)
                   * (1 - 0.56 * coherence);
        float d = x - neighbor - path;
        float t = saturate((v - (0.06 + 0.40 * b.x)) / (0.30 + 0.43 * b.y));
        float spread = sin(3.14159265 * t) * (0.17 + 0.32 * a.w);
        float width = (0.05 + 0.13 * a.w + spoke * (0.035 + 0.095 * b.z)) * (0.85 + 0.15 * bend);
        float trunk = IrisRibbon(d + (a.z - 0.5) * spread, width);
        float daughter = IrisRibbon(d - (a.z > 0.5 ? spread : -spread), width * (0.42 + 0.31 * b.w));
        height = max(height, max(trunk, daughter * (0.55 + 0.36 * b.y)) * (0.55 + 0.45 * a.y));
    }
    return height;
}

// Crypts are openings in the anterior mesh. Their centers follow the local
// collar, with a sparser, independent population on the ciliary surface.
float3 IrisCryptField(float u, float v, float collar, float count, uint key,
                      float prevalence, float openness, float peripheral, float disturbance)
{
    float sector = frac(u) * count;
    float4 a = IrisCellRandom((uint)sector, key);
    float4 b = IrisCellRandom((uint)sector, key + 113u);
    float center = lerp(collar + (a.y - 0.43) * (0.19 + 0.12 * openness), 0.40 + 0.39 * a.y, peripheral);
    float y = (v - center) / ((0.029 + 0.083 * b.x) * (0.52 + 1.18 * openness));
    float x = (frac(sector) - (0.35 + 0.30 * a.x)) / ((0.115 + 0.15 * a.z) * (0.62 + 0.78 * openness));
    x += (b.z - 0.5) * y * 0.85 + (b.y - 0.5) * min(1.7, y * y) * 0.55;
    // Angular taper and an uneven lip leave bridges of intact anterior stroma.
    float edge = 0.68 * (x * x + y * y) + 0.32 * (abs(x) + abs(y));
    edge += (disturbance - 0.5) * 0.85;
    float strength = smoothstep(0.92 - 0.79 * prevalence, 1.05 - 0.79 * prevalence, a.w) * (0.62 + 0.38 * b.w);
    float cavity = (1 - smoothstep(0.44, 1.20, edge)) * strength;
    // Inverse-map the intact fibers to either side of this very opening. The
    // displacement tapers to zero before the next sector and along both tips.
    float locality = exp2(-0.80 * x * x - 0.97 * y * y) * strength;
    locality *= smoothstep(0, 0.12, min(frac(sector), 1 - frac(sector)));
    float deflect = -x * locality * (0.29 + 0.21 * a.z) / count;
    return float3(cavity, deflect, abs(x) * locality);
}

float IrisFurrow(float u, float v, float band, float count, uint key, float coverage)
{
    float sector = frac(u) * count;
    float4 a = IrisCellRandom((uint)sector, key);
    float4 b = IrisCellRandom((uint)sector, key + 179u);
    float x = (frac(sector) - (0.41 + 0.18 * a.x)) / (0.13 + 0.28 * a.y);
    float taper = 1 - smoothstep(0.55, 1, abs(x));
    float arc = band + 0.105 * (a.z - 0.5) + 0.027 * (b.x - 0.5) * x
              + (0.012 + 0.018 * b.y) * (1 - x * x);
    float groove = IrisRibbon(v - arc, (0.008 + 0.016 * b.z) * (0.66 + 1.0 * coverage) * (0.54 + 0.46 * taper));
    return groove * taper * smoothstep(0.55 - 0.44 * coverage, 0.75 - 0.44 * coverage, a.w);
}

// Short feathered groups overlap at independent angles. Their local envelope
// lets fine strands die into the tissue instead of running from rim to pupil.
float IrisTuft(float u, float v, float count, float rows, uint key)
{
    float2 p = float2(frac(u) * count, v * rows + 32);
    uint2 cell = (uint2)floor(p);
    float4 a = IrisCellRandom(cell.x + 65537u * cell.y, key);
    float2 t = frac(p) - 0.5;
    float y = t.y - (a.y - 0.5) * 0.12;
    float x = t.x - (a.x - 0.5) * 0.13 - (a.z - 0.5) * y * 1.5 - (a.y - 0.5) * y * y * 1.3;
    float taper = saturate(1 - 3.1 * y * y);
    float cover = saturate(1 - 4.6 * x * x / max(0.14, taper) - 3.8 * y * y);
    cover *= smoothstep(0, 0.13, 0.5 - max(abs(t.x), abs(t.y)));
    float shaft = x * (3.3 + 2.4 * a.w) / (0.80 + 0.39 * y + 0.18 * taper);
    float strand = IrisRibbon(frac(shaft + a.z) - 0.5, 0.17 + 0.065 * a.x);
    return cover * (0.23 + 0.77 * strand) * (0.6 + 0.4 * a.w);
}

// Individual fiber shafts on a broad fascicle. Each group shares a heading,
// while the four fibers have separate angular origins, radial reach and taper.
float IrisFascicleThreads(float u, float v, float count, uint key)
{
    float sector = frac(u) * count;
    uint group = (uint)sector;
    float x = frac(sector) - 0.5;
    float4 heading = IrisCellRandom(group, key);
    float height = 0;
    [loop] for (uint i = 0u; i < 4u; ++i)
    {
        uint index = 4u * group + i;
        float4 fiber = IrisCellRandom(index, key + 5u);
        float reach = v * (2.3 + 1.6 * fiber.y) + 2 * heading.x + fiber.z;
        float t = frac(reach);
        float4 tip = IrisCellRandom(index + 65537u * (uint)floor(reach), key + 31u);
        float taper = smoothstep(0.02, 0.20 + 0.12 * tip.z, t) * (1 - smoothstep(0.63 + 0.14 * tip.x, 0.97, t));
        float origin = 0.25 * (i + 0.24 + 0.52 * fiber.x) - 0.5;
        float curve = (t - 0.5) * (heading.y - 0.5) * 0.22
                    + sin(3.14159265 * t) * ((heading.z - 0.5) * 0.14 + (tip.y - 0.5) * 0.11);
        float width = (0.019 + 0.026 * tip.w) * (0.39 + 0.61 * taper);
        height = max(height, IrisRibbon(x - origin - curve, width) * taper * (0.50 + 0.50 * fiber.w));
    }
    return height;
}

// The boundary between adjacent pockets makes a connected anterior mesh with
// irregular junctions. Warp both chart axes before measuring pocket distances.
float IrisNetwork(float u, float v, float count, uint key)
{
    float2 p = float2(frac(u) * count, 7.2 * v + 32);
    float2 cell = floor(p), f = frac(p);
    float first = 9, second = 9;
    [loop] for (int y = -1; y <= 1; ++y)
    {
        [loop] for (int x = -1; x <= 1; ++x)
        {
            float ix = cell.x + x;
            ix = ix < 0 ? ix + count : (ix >= count ? ix - count : ix);
            float2 site = 0.07 + 0.86 * IrisCellRandom((uint)ix + 65537u * (uint)(cell.y + y), key).xy;
            float2 offset = float2(x, y) + site - f;
            float d = dot(offset, offset);
            second = min(second, max(first, d));
            first = min(first, d);
        }
    }
    float distance = sqrt(second) - sqrt(first);
    return exp2(-17 * distance * distance);
}

// RGBA = fine striae, stromal relief, uneven pigment, signed folds/openings.
// 128/255 encodes intact tissue exactly in the linear RGBA8 cache.
float4 GenerateHumanIrisPattern(float turn, float tissue, float4 identity, float4 traits, float4 morphology)
{
    float u = frac(turn);
    float v = saturate(tissue);
    uint4 k = (uint4)(identity * 16777216.0);
    float collar = HumanIrisCollarRadius(u, identity, traits, morphology);
    // Coherent fibers can be densely packed and silky or grouped into distinct
    // spokes. At lower coherence, short oblique bundles and tufts take over.
    float coherence = smoothstep(0.20, 0.82, morphology.x);
    float fine = smoothstep(0.24, 0.78, traits.x);
    float silkWeight = coherence * fine;
    float spoke = coherence * (1 - fine);
    float woven = 1 - coherence;
    float dominance = smoothstep(0.07, 0.88, morphology.w);
    float openness = smoothstep(0.10, 0.85, morphology.y);
    float concentration = smoothstep(0.12, 0.87, morphology.z);
    float flow = IrisNoise(u, v, 13, 2.7, k.x + 7u) - 0.5;
    float twist = IrisNoise(u + identity.y, v, 37, 5.5, k.y + 19u) - 0.5;
    float stream = u + (flow * (0.014 + 0.016 * identity.z) + 0.0068 * twist) * (1 - 0.81 * coherence);
    float patch = IrisNoise(u, v, 4 + floor(4 * identity.x), 1.8, k.y + 101u);
    float prevalence = saturate(smoothstep(0.08, 0.92, traits.y) + (patch - 0.5) * 0.54 * concentration);
    float cryptU = u + 0.018 * flow;
    float edgeNoise = IrisNoise(stream, v, 107, 15, k.z + 89u);
    float3 primary = IrisCryptField(cryptU + identity.x, v, collar, floor(22 - 14 * openness + 10 * traits.y + 5 * identity.w),
                                    k.z, prevalence, openness, 0, edgeNoise);
    float3 outer = IrisCryptField(cryptU + identity.z, v, collar, floor(12 - 5 * openness + 6 * traits.y + 5 * identity.x),
                                  k.w + 191u, prevalence, openness, 1, edgeNoise);
    float crypt = max(primary.x, outer.x * (0.40 + 0.53 * openness));
    stream += primary.y + 0.73 * outer.y;
    float density = floor(15 + 45 * fine + 6 * identity.y - 6 * spoke);
    float bundles = IrisBundles(stream, v, density, k.y, spoke, coherence);
    float bed = IrisNoise(stream, v, density, 3.4 + 4.0 * woven, k.z);
    float crossing = u + (-flow * 0.010 + twist * 0.007 + 0.011 * (bed - 0.5)) * (1 - 0.85 * coherence)
                   + primary.y + 0.73 * outer.y;
    float weave = IrisNoise(crossing, v, 53 + floor(65 * fine), 7.2 + 5.5 * woven, k.y + 37u);
    float layerV = v + 0.10 * twist + 0.062 * (weave - 0.5) + 0.021 * (edgeNoise - 0.5);
    float network = IrisNetwork(crossing + 0.0043 * (edgeNoise - 0.5), layerV, floor(52 + 25 * traits.x), k.x + 19u);
    float tuftA = IrisTuft(stream + 0.0027 * (weave - 0.5), layerV, floor(33 + 47 * fine), 4.4 + 3.7 * woven, k.z);
    float tuftB = IrisTuft(crossing + identity.x, v + 0.051 * (bed - 0.5), floor(54 + 51 * fine), 6.2 + 4.4 * woven, k.y);
    float filament = IrisNoise(crossing + 0.0032 * (weave - 0.5), layerV, 162 + floor(159 * fine), 12 + 14 * woven, k.z + 43u);
    float silk = IrisNoise(stream - 0.0025 * (weave - 0.5), v, 287 + floor(150 * fine), 15 + 22 * woven, k.w + 53u);
    float fineBundle = IrisNoise(stream + 0.0046 * (edgeNoise - 0.5), v + 0.049 * (bed - 0.5),
                                 78 + floor(114 * fine), 5.8 + 9.4 * woven, k.z + 67u);
    float strands = lerp(fineBundle, filament, smoothstep(0.30, 0.71, weave));
    // Fine fibers lie across the face of a fascicle and remain visible inside
    // its wider troughs. Their direction follows its lobes with a local offset.
    float underlayer = IrisNoise(stream + 0.0048 * (edgeNoise - 0.5) + 0.0043 * (bed - 0.5),
                                 v + 0.046 * twist, 164 + floor(69 * fine), 14.7, k.y + 263u);
    float tuftRegion = IrisNoise(u + 0.01 * flow, v + 0.06 * twist, 19, 3.3, k.z + 283u);
    float tuftCover = lerp(0.10, 1.0, smoothstep(0.32, 0.70, 0.72 * tuftRegion + 0.28 * bed));
    // Only short pieces of the mesh are exposed between overlapping fibers.
    // Bridges collect along existing crypt flanks and fade in the intact stroma.
    float flank = max(primary.z, outer.z);
    float bridges = smoothstep(0.42, 0.72, 0.55 * weave + 0.45 * edgeNoise)
                  * (0.15 + 0.40 * bed + 0.85 * flank);
    float mesh = (network - 0.5) * bridges;
    float tufts = (0.52 * (tuftA - 0.10) + 0.48 * (tuftB - 0.10)) * tuftCover;
    float threadRelief = 0;
    [branch] if (spoke > 0.30)
    {
        float heading = stream + 0.0031 * twist + 0.0028 * (bed - 0.5);
        float threads = IrisFascicleThreads(heading, v, floor(67 + 15 * traits.x), k.x + 353u);
        threadRelief = (threads - 0.087) * smoothstep(0.30, 0.84, spoke);
    }
    float fiber = saturate(0.48 + (0.29 + 0.17 * silkWeight) * (filament - 0.5)
                      + (0.16 + 0.16 * silkWeight) * (silk - 0.5) + 0.19 * (strands - 0.5)
                      + (0.16 + 0.93 * woven) * tufts + (0.06 + 0.10 * woven) * mesh
                      + 0.25 * spoke * (underlayer - 0.5) + 0.52 * threadRelief);
    crypt *= 1 - 0.36 * smoothstep(0.32, 0.69, tuftA + 0.35 * tuftB);
    // Intact surface fibers interrupt the visible lip of a crypt. Its deeper
    // center remains open, including the larger openings in porous irises.
    float lip = smoothstep(0.02, 0.34, crypt) * (1 - 0.79 * smoothstep(0.42, 0.85, crypt));
    float crossingFiber = smoothstep(0.43, 0.72, 0.59 * underlayer + 0.26 * filament + 0.15 * bed);
    crypt *= 1 - (0.42 + 0.34 * spoke) * lip * crossingFiber;

    float folding = smoothstep(0.14, 0.81, traits.z);
    float folds = IrisFurrow(u + identity.x, v, 0.75 - 0.17 * folding, floor(3 + 3 * traits.z), k.w, folding)
                * smoothstep(0.33, 0.81, traits.z);
    folds = max(folds, IrisFurrow(u + identity.y, v, 0.83 - 0.09 * folding, floor(3 + 3 * traits.z), k.w + 211u, folding) * folding);
    folds = max(folds, IrisFurrow(u + identity.z, v, 0.91, 4, k.w + 227u, folding)) * smoothstep(0.07, 0.53, traits.z);
    float broad = IrisNoise(u, v, 11, 3.8, k.w + 61u);
    float pigment = saturate(0.5 + (0.20 + 0.88 * concentration) * (patch - 0.5)
                      + (0.63 - 0.29 * concentration) * (broad - 0.5) + 0.30 * (bed - 0.5) + 0.19 * (weave - 0.5));
    float compact = smoothstep(-0.17, 0.06, v - collar);
    float collarMesh = exp2(-abs(v - collar) * 18) * smoothstep(0.20, 0.75, 0.63 * bed + 0.37 * broad);
    // Several strands can emerge together as a broad radial fascicle. A second,
    // slower angular field leaves space between these groups at thumbnail scale.
    float fascicle = IrisNoise(stream, v, floor(7 + 8 * traits.x), 1.45 + 1.6 * woven, k.z + 229u);
    float ciliary = smoothstep(-0.09, 0.13, v - collar) * (1 - 0.46 * smoothstep(0.86, 1, v));
    float spokeBed = spoke * ciliary * (0.57 * (fascicle - 0.5) + 0.69 * (bundles - 0.20) * (0.35 + 0.65 * fascicle));
    float stroma = (0.09 + 0.12 * compact) * (bundles - 0.24) * (0.33 + 0.87 * weave)
                 + 0.29 * (bed - 0.5) + 0.21 * (weave - 0.5) + (0.07 + 0.12 * woven) * mesh;
    float support = saturate(0.47 + spokeBed + (0.50 + 1.01 * dominance) * stroma
                    + (0.05 + 0.43 * woven) * tufts + (0.04 + 0.045 * silkWeight) * (filament - 0.5)
                    + (0.09 + 0.10 * dominance + 0.06 * silkWeight) * (strands - 0.5)
                    + (0.21 * spoke + 0.11 * woven * (1 - tuftCover)) * (underlayer - 0.5)
                    + 0.063 * spoke * (filament - 0.5) + 0.31 * threadRelief
                    + flank * (0.09 + 0.18 * openness) * (0.66 * bundles + 0.34 * weave)
                    + (0.044 + 0.22 * traits.w) * collarMesh * (0.44 + 0.56 * strands));
    const float neutral = 128.0 / 255.0;
    return float4(fiber, support, pigment, neutral + crypt * (1 - neutral) - folds * neutral * (1 - crypt));
}

#endif
