// Depth-aware post stack (ps_3_0): AO, sun contact shadows, bloom, god rays, water, haze, vibrance, sharpen.
sampler frame : register(s0);
sampler depthMap : register(s1);
sampler shadeMap : register(s2);
sampler glowNear : register(s3);
sampler glowWide : register(s4);
sampler rayMap : register(s5);
sampler noiseMap : register(s6);

float4 lens : register(c0);     // 1/m00, 1/m11, m20, m21 of the projection matrix
float4 range : register(c1);    // m32, m22, 1/width, 1/height
float4 right : register(c2);
float4 up : register(c3);
float4 forward : register(c4);
float4 eye : register(c5);
float4 texel : register(c6);    // xy source texel size, zw blur direction
float4 sun : register(c7);      // xyz direction to the sun, w strength
float4 spot : register(c8);     // xy sun position on screen, z visibility, w aspect ratio
float4 sunColor : register(c9); // rgb sun color, w time in seconds
float4 power : register(c10);   // bloom, rays, soft shadows, haze (each 0..1)
float4 power2 : register(c11);  // water, vibrance, sharpness (0..1); w = 1 when depth is available
float4 fogColor : register(c12);// rgb fog color, w draw distance

float Raw(float2 uv) { return tex2Dlod(depthMap, float4(uv + range.zw * 0.5, 0, 0)).r; }
float Far(float raw) { return range.x / (raw - range.y); }

float3 View(float2 uv) // view ray with length 1 along forward
{
    float2 p = (float2(uv.x * 2 - 1, 1 - uv.y * 2) - lens.zw) * lens.xy;
    return right.xyz * p.x + up.xyz * p.y + forward.xyz;
}

float3 At(float2 uv) // snap to the depth texel that was actually read, otherwise flat roads show banding
{
    uv = floor(uv / range.zw + 0.5) * range.zw;
    return eye.xyz + View(uv) * Far(Raw(uv));
}

float3 Screen(float3 p) // world point -> screen uv and view depth
{
    float3 v = p - eye.xyz;
    float z = dot(v, forward.xyz);
    float2 n = float2(dot(v, right.xyz), dot(v, up.xyz)) / (lens.xy * max(z, 0.01)) + lens.zw;
    return float3(n.x * 0.5 + 0.5, 0.5 - n.y * 0.5, z);
}

float Jitter(float2 uv) { return frac(52.9829189 * frac(dot(floor(uv / range.zw), float2(0.06711056, 0.00583715)))); }

float3 Normal(float2 uv, float3 p)
{
    float2 s = range.zw * 1.5;
    float3 l = p - At(uv - float2(s.x, 0)), r = At(uv + float2(s.x, 0)) - p;
    float3 t = p - At(uv - float2(0, s.y)), b = At(uv + float2(0, s.y)) - p;
    float3 n = normalize(cross(dot(l, l) < dot(r, r) ? l : r, dot(t, t) < dot(b, b) ? t : b));
    return dot(n, eye.xyz - p) < 0 ? -n : n;
}

// ---- ambient occlusion and short sun shadows (half resolution)

float4 Occlusion(float2 uv : TEXCOORD0) : COLOR
{
    float raw = Raw(uv), z = Far(raw);
    if (raw > 0.99999 || z > 260) return float4(1, 1, 1, 1);
    float3 p = At(uv), n = Normal(uv, p);
    float noise = Jitter(uv), dark = 0, radius = min(0.9, 0.35 + z * 0.02);
    float2 size = radius * 0.5 / (lens.xy * z);
    [unroll] for (int i = 0; i < 12; i++)
    {
        float a = (i + noise) * 2.39996, r = sqrt((i + 0.5) / 12);
        float2 at = uv + float2(cos(a), sin(a)) * r * min(size, 0.12);
        float3 d = At(at) - p;
        float l = length(d) + 1e-4;
        dark += saturate(dot(n, d) / l - 0.12) * saturate(1.6 - l / radius);
    }
    dark = saturate(1 - dark / 12 * 2.6);
    dark *= dark;

    // march towards the sun: a point is shaded if something visible on screen blocks the path
    float lit = 1, facing = dot(n, sun.xyz);
    if (sun.w > 0.01 && facing > 0.02)
    {
        float reach = min(5, 0.8 + z * 0.12), hit = 0;
        float3 from = p + n * (0.02 + z * 0.0025);
        [unroll] for (int j = 0; j < 18; j++)
        {
            float t = (j + noise) / 18;
            float3 q = Screen(from + sun.xyz * reach * t * t);
            float gap = q.z - Far(Raw(q.xy));
            float inside = step(0, q.x) * step(q.x, 1) * step(0, q.y) * step(q.y, 1);
            hit = max(hit, inside * step(0.03 + z * 0.003, gap) * step(gap, 0.5 + reach * 0.35) * (1 - t * t));
        }
        lit = 1 - hit * sun.w;
    }
    float fade = saturate((260 - z) / 120);
    return float4(lerp(1, dark, fade), lerp(1, lit, saturate((150 - z) / 60)), 1, 1);
}

float4 Smooth(float2 uv : TEXCOORD0) : COLOR // depth-aware blur, does not bleed across object edges
{
    float z = Far(Raw(uv));
    float3 sum = 0;
    [unroll] for (int i = -3; i <= 3; i++)
    {
        float2 at = uv + texel.zw * i * 1.4;
        float w = exp(-i * i * 0.14) * saturate(1 - abs(Far(Raw(at)) - z) / (0.12 + z * 0.02)) + 1e-4;
        sum += float3(tex2Dlod(frame, float4(at + texel.xy * 0.5, 0, 0)).rg, 1) * w;
    }
    return float4(sum.xy / sum.z, 1, 1);
}

// ---- bloom

float4 Bright(float2 uv : TEXCOORD0) : COLOR
{
    float3 c = 0;
    [unroll] for (int i = 0; i < 4; i++) c += tex2Dlod(frame, float4(uv + texel.xy * float2(i % 2 * 2 - 0.5, i / 2 * 2 - 0.5), 0, 0)).rgb * 0.25;
    float l = max(c.r, max(c.g, c.b));
    return float4(c * smoothstep(0.62, 1.0, l), 1);
}

float4 Blur(float2 uv : TEXCOORD0) : COLOR
{
    float3 c = 0;
    float sum = 0;
    [unroll] for (int i = -5; i <= 5; i++)
    {
        float w = exp(-i * i * 0.10);
        c += tex2Dlod(frame, float4(uv + texel.zw * i * 1.3 + texel.xy * 0.5, 0, 0)).rgb * w;
        sum += w;
    }
    return float4(c / sum, 1);
}

// ---- god rays: accumulate sky light on the way to the sun

float4 Rays(float2 uv : TEXCOORD0) : COLOR
{
    float2 way = (spot.xy - uv) * 0.92;
    float noise = Jitter(uv * 0.25 + 0.37), sum = 0;
    [unroll] for (int i = 0; i < 40; i++)
    {
        float t = (i + noise) / 40;
        float2 at = uv + way * t, d = (at - spot.xy) * float2(spot.w, 1);
        float3 c = tex2Dlod(frame, float4(at, 0, 0)).rgb;
        float open = power2.w > 0.5 ? step(0.99999, Raw(at)) : smoothstep(0.72, 0.95, dot(c, 0.3333));
        float inside = step(0, at.x) * step(at.x, 1) * step(0, at.y) * step(at.y, 1);
        sum += open * inside * (0.35 + 0.65 * dot(c, 0.3333)) * exp(-dot(d, d) * 9) * (0.4 + 0.6 * t);
    }
    float2 e = (uv - spot.xy) * float2(spot.w, 1);
    return float4((sum / 40 * 1.5 * exp(-dot(e, e) * 1.8)).xxx, 1);
}

// ---- water: waves, shoreline reflection, sun glints

float3 Wave(float2 p, float z)
{
    float t = sunColor.w;
    float2 a = tex2Dlod(noiseMap, float4(p * 0.021 + float2(t * 0.011, t * 0.007), 0, 0)).ra, b = tex2Dlod(noiseMap, float4(p.yx * 0.057 - float2(t * 0.017, -t * 0.013), 0, 0)).ra;
    float2 a2 = tex2Dlod(noiseMap, float4(p * 0.021 + float2(t * 0.011 + 0.03, t * 0.007), 0, 0)).ra, a3 = tex2Dlod(noiseMap, float4(p * 0.021 + float2(t * 0.011, t * 0.007 + 0.03), 0, 0)).ra;
    float2 b2 = tex2Dlod(noiseMap, float4(p.yx * 0.057 - float2(t * 0.017 - 0.03, -t * 0.013), 0, 0)).ra, b3 = tex2Dlod(noiseMap, float4(p.yx * 0.057 - float2(t * 0.017, -t * 0.013 - 0.03), 0, 0)).ra;
    float k = 1.5 / (1 + z * 0.012);
    return normalize(float3((a.y - a2.y + (b.y - b3.y) * 0.8) * k, (a.y - a3.y + (b.y - b2.y) * 0.8) * k, 1));
}

float3 Heaven(float3 d) // sky color in direction d: sampled from screen if the sky is visible there, haze otherwise
{
    float3 q = Screen(eye.xyz + d * 1000);
    float2 at = clamp(q.xy, 0.01, 0.99);
    float seen = step(0.01, q.z) * step(0.99999, Raw(at)) * saturate((0.5 - abs(q.x - 0.5)) * 8) * saturate((0.5 - abs(q.y - 0.5)) * 8);
    float3 base = lerp(fogColor.rgb, fogColor.rgb * float3(0.62, 0.78, 1.02), saturate(d.z * 1.6));
    return lerp(base, tex2Dlod(frame, float4(at, 0, 0)).rgb, seen);
}

float3 Water(float2 uv, float3 view, float3 color, float raw)
{
    // if the view ray reaches sea level (z = 0) before the bottom it is water, even without water depth
    float z = raw > 0.99999 ? 1e5 : Far(raw), t = -eye.z / min(view.z, -1e-4);
    float bottom = eye.z + view.z * z;
    float mask = (1 - smoothstep(0.12, 0.5, bottom)) * step(view.z, -0.002) * step(0.4, eye.z) * step(raw, 0.99999) * saturate((1500 - t) / 500);
    if (mask < 0.01) return color;
    float3 p = eye.xyz + view * min(t, z), dir = normalize(view), n = Wave(p.xy, t), r = reflect(dir, n);
    r.z = abs(r.z) + 0.01;
    float3 mirror = Heaven(r);
    float step1 = 0.6 + t * 0.05, found = 0;
    float3 q = p, best = 0;
    [unroll] for (int i = 0; i < 20; i++)
    {
        q += r * step1;
        step1 *= 1.22;
        float3 s = Screen(q);
        float ground = Raw(s.xy), gap = s.z - Far(ground);
        float ok = step(ground, 0.99999) * step(0.05, gap) * step(gap, step1 * 1.6 + 1) * step(0.1, s.z) * step(0, s.x) * step(s.x, 1) * step(0, s.y) * step(s.y, 1) * (1 - found);
        best = lerp(best, float3(s.xy, 1), ok);
        found = max(found, ok);
    }
    float edge = saturate((0.5 - abs(best.x - 0.5)) * 10) * saturate((0.5 - abs(best.y - 0.5)) * 10);
    mirror = lerp(mirror, tex2Dlod(frame, float4(best.xy, 0, 0)).rgb, found * edge);
    float fresnel = 0.06 + 0.94 * pow(1 - saturate(dot(-dir, n)), 4);
    float3 deep = color * float3(0.72, 0.94, 1.0);
    float3 result = lerp(deep, mirror, fresnel);
    result += sunColor.rgb * sun.w * (pow(saturate(dot(r, sun.xyz)), 420) * 2.6 + pow(saturate(dot(r, sun.xyz)), 40) * 0.16);
    return lerp(color, result, mask * power2.x);
}

float4 Final(float2 uv : TEXCOORD0) : COLOR
{
    float2 half1 = range.zw * 0.5;
    float3 c = tex2Dlod(frame, float4(uv + half1, 0, 0)).rgb, view = View(uv);
    float3 near = 0;
    [unroll] for (int i = 0; i < 4; i++) near += tex2Dlod(frame, float4(uv + half1 + range.zw * float2(i == 0 ? 1 : i == 1 ? -1 : 0, i == 2 ? 1 : i == 3 ? -1 : 0), 0, 0)).rgb * 0.25;
    c = max(0, c + clamp((c - near) * power2.z * 1.1, -0.09, 0.09));

    if (power2.w > 0.5)
    {
        float raw = Raw(uv), sky = step(0.99999, raw);
        float2 shade = tex2Dlod(shadeMap, float4(uv + half1, 0, 0)).rg;
        c *= lerp(1, shade.x, power.z * (1 - sky));
        c *= lerp(float3(1, 1, 1), float3(0.50, 0.56, 0.70), (1 - shade.y) * power.z * (1 - sky));
        if (power2.x > 0.001) c = Water(uv, view, c, raw);

        float3 dir = normalize(view);
        float z = min(Far(raw), 3000) * length(view), high = max(0, eye.z + dir.z * z * 0.5);
        float mist = (1 - exp(-z * 0.0026 * power.w)) * exp(-high * 0.006) * 0.75;
        mist = lerp(mist, 0.5 * power.w * exp(-max(0, dir.z) * 8), sky);
        float3 air = lerp(fogColor.rgb * 1.04, sunColor.rgb, pow(saturate(dot(dir, sun.xyz)), 5) * 0.65 * sun.w);
        c = lerp(c, air, saturate(mist * power.w));
    }

    float3 glow = tex2Dlod(glowNear, float4(uv, 0, 0)).rgb * 0.45 + tex2Dlod(glowWide, float4(uv, 0, 0)).rgb * 0.65;
    c = 1 - (1 - saturate(c)) * (1 - saturate(glow * power.x));
    c = 1 - (1 - c) * (1 - saturate(tex2Dlod(rayMap, float4(uv, 0, 0)).r * sunColor.rgb * power.y * sun.w * spot.z));

    // vibrance: stronger on washed-out colors; warm highlights, cool shadows
    float grey = dot(c, float3(0.299, 0.587, 0.114)), most = max(c.r, max(c.g, c.b)), least = min(c.r, min(c.g, c.b));
    float3 v = lerp(grey.xxx, c, 1 + 0.42 * (1 - (most - least)));
    v = lerp(v, v * v * (3 - 2 * v), 0.42);
    v *= lerp(float3(0.95, 0.99, 1.06), float3(1.06, 1.01, 0.93), smoothstep(0.15, 0.75, grey));
    c = lerp(c, saturate(v), power2.y);
    return float4(c + (Jitter(uv) - 0.5) / 255, 1);
}
