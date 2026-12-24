sampler Source : register(s0);
float2 BlurStep;

float4 Extract(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float4 c = tex2D(Source, uv);
    float peak = max(c.r, max(c.g, c.b));
    // Lights And Shadows-style soft bright-pass, applied only to the isolated weapon source.
    return c * smoothstep(0.47, 0.93, peak) * tint;
}

float4 Blur(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float4 c = tex2D(Source, uv) * 0.227027;
    c += tex2D(Source, uv + BlurStep * 1.384615) * 0.316216;
    c += tex2D(Source, uv - BlurStep * 1.384615) * 0.316216;
    c += tex2D(Source, uv + BlurStep * 3.230769) * 0.070270;
    c += tex2D(Source, uv - BlurStep * 3.230769) * 0.070270;
    return c * tint;
}

technique Bloom
{
    pass Extract { PixelShader = compile ps_2_0 Extract(); }
    pass Blur { PixelShader = compile ps_2_0 Blur(); }
}
