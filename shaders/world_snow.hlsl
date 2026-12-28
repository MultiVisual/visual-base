// World-space snow from the depth buffer (vs_3_0 Vertex + ps_3_0 Pixel). World is Z-up, units are metres.
sampler depthMap : register(s0);
sampler noiseMap : register(s1);
sampler roofMap : register(s2); // height of the topmost surface around the player, 64 x 64 m, wrapping

float4 lens : register(c0);   // 1/m00, 1/m11, m20, m21 of the projection matrix
float4 range : register(c1);  // m32, m22, 1/width, 1/height
float4 right : register(c2);
float4 up : register(c3);
float4 forward : register(c4);
float4 eye : register(c5);
float4 snow : register(c6);   // x amount, y sea level, z roof-map radius, w opacity limit
float4 light : register(c7);
float4 fogColor : register(c8);
float4 fog : register(c9);    // x fog start, y fog end, z fog enabled
float4 me : register(c10);
float4 capsules[16] : register(c12);
float4 boxes[36] : register(c28); // 3 rows per box: axes divided by half-size, plus centre

float3 At(float2 uv)
{
    float z = range.x / (tex2Dlod(depthMap, float4(uv + range.zw * 0.5, 0, 0)).r - range.y);
    float2 p = (float2(uv.x * 2 - 1, 1 - uv.y * 2) - lens.zw) * lens.xy * z;
    return eye.xyz + right.xyz * p.x + up.xyz * p.y + forward.xyz * z;
}

float Roof(float2 cell) { return tex2Dlod(roofMap, float4((cell + 0.5) / 64, 0, 0)).r; }

void Vertex(float4 p : POSITION, float2 uv : TEXCOORD0, out float4 o : POSITION, out float2 t : TEXCOORD0)
{
    o = p;
    t = uv;
}

float4 Pixel(float2 uv : TEXCOORD0) : COLOR
{
    float raw = tex2Dlod(depthMap, float4(uv + range.zw * 0.5, 0, 0)).r;
    float3 p = At(uv);
    float far = dot(p - eye.xyz, forward.xyz);

    // normal from neighbours on the same surface: take the side where depth changes less
    float2 s = range.zw * (1 + saturate(far / 120));
    float3 l = p - At(uv - float2(s.x, 0)), r = At(uv + float2(s.x, 0)) - p;
    float3 t = p - At(uv - float2(0, s.y)), b = At(uv + float2(0, s.y)) - p;
    float3 h = dot(l, l) < dot(r, r) ? l : r, v = dot(t, t) < dot(b, b) ? t : b;
    float3 n = normalize(cross(h, v));
    if (dot(n, eye.xyz - p) < 0) n = -n;

    float amount = smoothstep(0.5, 0.78, n.z) * step(raw, 0.99999) * step(snow.y, p.z);

    // no snow under low roofs near the player; bridges and overpasses still get covered
    float2 g = floor(p.xy), f = p.xy - g;
    float4 top = float4(Roof(g), Roof(g + float2(1, 0)), Roof(g + float2(0, 1)), Roof(g + 1));
    float4 under = step(p.z + 2.2, top) * step(top, p.z + 5);
    float covered = lerp(lerp(under.x, under.y, f.x), lerp(under.z, under.w, f.x), f.y);
    amount *= 1 - covered * saturate((snow.z - distance(p.xy, me.xy)) / 4);

    // moving characters and vehicles are cut out, otherwise snow would slide across them
    [unroll] for (int i = 0; i < 16; i++)
    {
        float3 d = p - capsules[i].xyz;
        amount *= saturate(max((dot(d.xy, d.xy) - 0.45) * 6, max(abs(d.z) - 1.15, -0.8 - d.z) * 12));
    }
    [unroll] for (int c = 0; c < 12; c++)
    {
        float3 q = float3(dot(float4(p, 1), boxes[c * 3]), dot(float4(p, 1), boxes[c * 3 + 1]), dot(float4(p, 1), boxes[c * 3 + 2]));
        amount *= saturate((max(abs(q.x), max(abs(q.y), abs(q.z))) - 1) * 24);
    }

    // three noise scales hide tiling at distance
    float4 near = tex2D(noiseMap, p.xy * 0.2), mid = tex2D(noiseMap, p.yx * 0.047), wide = tex2D(noiseMap, p.xy * 0.0093);
    float t1 = near.a * 0.45 + mid.a * 0.35 + wide.a * 0.2;
    float alpha = min(saturate(2 * (t1 + snow.x * amount - 0.5)), snow.w) * saturate(amount * 4);

    float3 color = light.rgb * (0.35 + 0.65 * near.rgb) * (0.78 + 0.22 * n.z);
    float clear = saturate((fog.y - far) / max(1, fog.y - fog.x));
    color = lerp(color, lerp(fogColor.rgb, color, clear), fog.z);
    return float4(color, alpha);
}
