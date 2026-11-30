sampler DyedTexture : register(s0);
sampler OriginalTexture : register(s1);

float4 CorrectBrightness(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float4 original = tex2D(OriginalTexture, uv);
    float3 dyed = max(tex2D(DyedTexture, uv).rgb, 0.0);
    float sourceSum = dot(max(original.rgb, 0.0), float3(1.0, 1.0, 1.0));
    float dyedSum = dot(dyed, float3(1.0, 1.0, 1.0));
    // Preserve the dye's RGB ratios; lock its total to the original in both directions.
    float3 corrected = dyedSum > 0.000001
        ? dyed * (sourceSum / dyedSum)
        : max(original.rgb, 0.0);
    // The dye changes color, not shield visibility or its ready/hit/fade brightness envelope.
    return float4(corrected * tint.rgb, original.a * tint.a);
}
technique Technique1
{
    pass P0 { PixelShader = compile ps_3_0 CorrectBrightness(); }
}
