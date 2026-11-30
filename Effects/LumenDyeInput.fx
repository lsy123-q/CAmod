sampler OriginalTexture : register(s0);

float4 PrepareDyeInput(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float4 source = tex2D(OriginalTexture, uv);
    float3 rgb = max(source.rgb, 0.0);
    float peak = max(1.0, max(rgb.r, max(rgb.g, rgb.b)));
    float alpha = saturate(source.a * tint.a);
    // Armor dyes expect ordinary premultiplied sprite pixels, not HDR emissions.
    // Preserve hue while fitting RGB to 0..1, then encode standard sprite alpha.
    return float4((rgb / peak) * tint.rgb * alpha, alpha);
}
technique Technique1
{
    pass P0 { PixelShader = compile ps_3_0 PrepareDyeInput(); }
}
