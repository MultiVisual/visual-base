Texture2D atlas : register(t0);
SamplerState smp : register(s0);
struct V { float4 pos : SV_Position; float2 uv : TEXCOORD; float4 col : COLOR; };
V vs(float2 pos : POSITION, float2 uv : TEXCOORD, float4 col : COLOR) {
    V o; o.pos = float4(pos, 0, 1); o.uv = uv; o.col = col; return o;
}
float4 ps(V i) : SV_Target {
    return float4(i.col.rgb, i.col.a * atlas.Sample(smp, i.uv).r);
}
