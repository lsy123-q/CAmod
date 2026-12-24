sampler MaskTexture : register(s0)
{
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = None;
    AddressU = Clamp;
    AddressV = Clamp;
};
sampler LayerTexture : register(s1);
sampler NightLayerTexture : register(s2);
float2 ScreenSize, LayerSize, NightLayerSize, WorldOffset;
float NightBlend, AdditiveMode, DaySaturation;
float LayerTravel, LayerTextureScale, EdgeThickness, CompositeOpacity;
float4 EdgeTint, LayerTint, OuterEdgeTint, NightAdditiveEdgeTint, DayAdditiveEdgeTint;
float4 Composite(float4 sampleColor : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float alpha = tex2D(MaskTexture, uv).a;
    float2 pixel = EdgeThickness / ScreenSize;
    // Dilate the silhouette; its original pixels remain entirely filled by the fire layer.
    float expanded = alpha;
    expanded = max(expanded, tex2D(MaskTexture, uv - float2(pixel.x, 0)).a);
    expanded = max(expanded, tex2D(MaskTexture, uv + float2(pixel.x, 0)).a);
    expanded = max(expanded, tex2D(MaskTexture, uv - float2(0, pixel.y)).a);
    expanded = max(expanded, tex2D(MaskTexture, uv + float2(0, pixel.y)).a);
    float2 diagonal = pixel * 0.70710678;
    expanded = max(expanded, tex2D(MaskTexture, uv + diagonal).a);
    expanded = max(expanded, tex2D(MaskTexture, uv - diagonal).a);
    expanded = max(expanded, tex2D(MaskTexture, uv + float2(diagonal.x, -diagonal.y)).a);
    expanded = max(expanded, tex2D(MaskTexture, uv + float2(-diagonal.x, diagonal.y)).a);
    // A second, dark contour sits outside the existing gold edge in daylight.
    float2 outerPixel = (EdgeThickness + 2.0) / ScreenSize;
    float outer = expanded;
    outer = max(outer, tex2D(MaskTexture, uv - float2(outerPixel.x, 0)).a);
    outer = max(outer, tex2D(MaskTexture, uv + float2(outerPixel.x, 0)).a);
    outer = max(outer, tex2D(MaskTexture, uv - float2(0, outerPixel.y)).a);
    outer = max(outer, tex2D(MaskTexture, uv + float2(0, outerPixel.y)).a);
    float2 outerDiagonal = outerPixel * 0.70710678;
    outer = max(outer, tex2D(MaskTexture, uv + outerDiagonal).a);
    outer = max(outer, tex2D(MaskTexture, uv - outerDiagonal).a);
    outer = max(outer, tex2D(MaskTexture, uv + float2(outerDiagonal.x, -outerDiagonal.y)).a);
    outer = max(outer, tex2D(MaskTexture, uv + float2(-outerDiagonal.x, outerDiagonal.y)).a);
    float2 layerUV = (uv * ScreenSize + WorldOffset + float2(0, LayerTravel)) / (LayerSize * LayerTextureScale);
    float2 nightUV = (uv * ScreenSize + WorldOffset + float2(0, LayerTravel)) / (NightLayerSize * LayerTextureScale);
    float3 fire = lerp(tex2D(LayerTexture, layerUV).rgb, tex2D(NightLayerTexture, nightUV).rgb, NightBlend);
    float edgeAlpha = max(0, expanded - alpha) * EdgeTint.a;
    // Smooth coverage rather than a pixel-cut silhouette; preserve fading mask opacity.
    float outerCoverage = outer * smoothstep(0.0, 1.0, outer);
    float innerCoverage = expanded * smoothstep(0.0, 1.0, expanded);
    float outerAlpha = max(0, outerCoverage - innerCoverage) * (1.0 - NightBlend) * OuterEdgeTint.a;
    float3 color = fire * LayerTint.rgb * alpha + EdgeTint.rgb * edgeAlpha
        + OuterEdgeTint.rgb * outerAlpha;
    // Each time of day has an independent additive edge tint; the dark outer line stays alpha-only.
    float3 emission = fire * LayerTint.rgb * alpha
        + NightAdditiveEdgeTint.rgb * NightAdditiveEdgeTint.a
        * max(0, expanded - alpha) * NightBlend
        + DayAdditiveEdgeTint.rgb * DayAdditiveEdgeTint.a
        * max(0, expanded - alpha) * (1.0 - NightBlend);
    color = lerp(color, emission, AdditiveMode);
    float luminance = dot(color, float3(0.2126, 0.7152, 0.0722));
    color = max(0.0, lerp(luminance.xxx, color, lerp(DaySaturation, 1.0, NightBlend)));
    return float4(color * sampleColor.rgb * CompositeOpacity,
        (alpha + edgeAlpha + outerAlpha) * sampleColor.a * CompositeOpacity * (1.0 - AdditiveMode));
}
technique Technique1 { pass P0 { PixelShader = compile ps_3_0 Composite(); } }
