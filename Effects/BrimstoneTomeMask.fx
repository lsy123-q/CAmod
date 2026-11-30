sampler MaskTexture : register(s0);
sampler LayerTexture : register(s1);
float2 ScreenSize, LayerSize, WorldOffset;
float LayerTravel, LayerTextureScale, EdgeThickness, CompositeOpacity;
float4 LayerDarkTint, LayerTint, EdgeTint;
float4 Composite(float4 sampleColor : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float4 mask = tex2D(MaskTexture, uv);
    float2 pixel = EdgeThickness / ScreenSize;
    float outside = 1.0 - step(0.00001, mask.a);
    float left = tex2D(MaskTexture, uv - float2(pixel.x, 0)).a + outside;
    float right = tex2D(MaskTexture, uv + float2(pixel.x, 0)).a + outside;
    float top = tex2D(MaskTexture, uv - float2(0, pixel.y)).a + outside;
    float bottom = tex2D(MaskTexture, uv + float2(0, pixel.y)).a + outside;
    float interior = 1.0 - saturate(step(left, 0.0) + step(right, 0.0) + step(top, 0.0) + step(bottom, 0.0));
    // Positive source Y makes the visible pattern travel upward. Exactly one layer sample.
    float2 layerUV = (uv * ScreenSize + WorldOffset + float2(0, LayerTravel)) / (LayerSize * LayerTextureScale);
    float gray = tex2D(LayerTexture, layerUV).r;
    float3 color = lerp(EdgeTint.rgb, lerp(LayerDarkTint.rgb, LayerTint.rgb, gray), interior);
    return float4(color * sampleColor.rgb * mask.a * CompositeOpacity, mask.a * sampleColor.a * CompositeOpacity);
}
technique Technique1 { pass P0 { PixelShader = compile ps_2_0 Composite(); } }
