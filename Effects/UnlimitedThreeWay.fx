sampler MaskTexture : register(s0);
sampler LayerTexture : register(s1);

float2 ScreenSize;
float2 LayerSize;
float2 WorldOffset;
float LayerTravel;
float4 LayerTint;
float4 EdgeTint;
float AdditiveMode;
float CompositeOpacity;

float4 Composite(float4 sampleColor : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float4 mask = tex2D(MaskTexture, uv);
    float2 pixel = 2.0 / ScreenSize;
    float alphaOffset = 1.0 - step(0.00001, mask.a);
    float left = tex2D(MaskTexture, uv - float2(pixel.x, 0)).a + alphaOffset;
    float right = tex2D(MaskTexture, uv + float2(pixel.x, 0)).a + alphaOffset;
    float top = tex2D(MaskTexture, uv - float2(0, pixel.y)).a + alphaOffset;
    float bottom = tex2D(MaskTexture, uv + float2(0, pixel.y)).a + alphaOffset;
    float interior = 1.0 - saturate(
        step(left, 0.0) + step(right, 0.0) +
        step(top, 0.0) + step(bottom, 0.0));

    float2 worldUV = (uv * ScreenSize + WorldOffset) / LayerSize;
    // Subtract travel so visible features move towards 12, 4 and 8 o'clock.
    float3 a = tex2D(LayerTexture,
        worldUV - float2(0.0, -1.0) * LayerTravel / LayerSize).rgb;
    float3 b = tex2D(LayerTexture,
        worldUV - float2(0.8660254, 0.5) * LayerTravel / LayerSize).rgb;
    float3 c = tex2D(LayerTexture,
        worldUV - float2(-0.8660254, 0.5) * LayerTravel / LayerSize).rgb;
    float3 mixed = (a + b + c) / 3.0;

    // RGB averaging, not three alpha-over draws. Texture brightness never reduces alpha.
    float alpha = mask.a * sampleColor.a;
    float3 color = lerp(EdgeTint.rgb, mixed * LayerTint.rgb, interior);
    return float4(color * sampleColor.rgb * mask.a * CompositeOpacity, alpha * (1.0 - saturate(AdditiveMode)) * CompositeOpacity);
}

technique Technique1
{
    pass P0
    {
        PixelShader = compile ps_2_0 Composite();
    }
}