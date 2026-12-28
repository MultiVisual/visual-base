// Full-screen color grade. ps_3_0, entry point: Pixel.
sampler frame : register(s0);
float4 tone : register(c0);   // x saturation, y contrast, z shadow lift; c1/c2: rgb tint of shadows/highlights
float4 dark : register(c1);
float4 bright : register(c2);
float4 power : register(c3);  // x strength 0..1, yz half-texel offset

float4 Pixel(float2 uv : TEXCOORD0) : COLOR
{
    float3 source = tex2Dlod(frame, float4(uv + power.yz, 0, 0)).rgb;
    float grey = dot(source, float3(0.299, 0.587, 0.114));
    float3 c = lerp(grey.xxx, source, tone.x);
    c = (c - 0.5) * tone.y + 0.5 + tone.z;
    c *= lerp(dark.rgb, bright.rgb, smoothstep(0.15, 0.75, grey));
    return float4(lerp(source, saturate(c), power.x), 1);
}
