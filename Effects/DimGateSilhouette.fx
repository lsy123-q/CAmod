sampler Source : register(s0);
float3 uColor;
float uStrength;
float2 uTexel;
float uThickness;
float uOpacity;
float uInterior;
float uMinCoverage;
float uMinBrightness;
texture SilhouetteImage;
sampler SilhouetteSampler = sampler_state { Texture = <SilhouetteImage>; MinFilter = POINT; MagFilter = POINT; AddressU = Clamp; AddressV = Clamp; };

float4 LayerPixel(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float4 original = tex2D(Source, uv);
    float a = original.a;
    float visible = step(0.001, a);
    float2 stepUV = uTexel * uThickness;
    float neighbor = min(min(tex2D(Source, uv + float2(stepUV.x, 0)).a, tex2D(Source, uv - float2(stepUV.x, 0)).a),
        min(tex2D(Source, uv + float2(0, stepUV.y)).a, tex2D(Source, uv - float2(0, stepUV.y)).a));
    float edge = saturate((a - neighbor) * 8.0);
    float fill = lerp(uInterior, 1.0, edge);
    float coverage = max(a, uMinCoverage) * visible;
    float3 silhouette = uColor * max(coverage * uOpacity, uMinBrightness * visible) * fill;
    // Coverage is used only for occlusion here, never as final additive alpha.
    // A front layer replaces both the fill and contour of every layer underneath.
    return float4(silhouette * tint.rgb, coverage * tint.a);
}
float4 Silhouette(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float4 original = tex2D(Source, uv);
    float3 silhouette = tex2D(SilhouetteSampler, uv).rgb;
    return float4(lerp(original.rgb, silhouette, uStrength) * tint.rgb,
        original.a * (1.0 - uStrength) * tint.a);
}
technique DimGate
{
    pass Silhouette { PixelShader = compile ps_3_0 Silhouette(); }
}

technique Layer { pass LayerPass { PixelShader = compile ps_3_0 LayerPixel(); } }
