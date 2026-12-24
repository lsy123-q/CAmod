sampler Source : register(s0);
texture SecondTexture;
sampler Second = sampler_state { Texture = <SecondTexture>; MinFilter = Linear; MagFilter = Linear; MipFilter = None; AddressU = Clamp; AddressV = Clamp; };
float Time, EvolutionTime, BeamOffset;
float Intensity, CoreIntensity, Opacity, GlowMaxBrightness, Width, CoreWidth, CoreSoftness, GlowWidth;
float StartStraightLength, StartTransition, FlowSpeed, AdditiveNoiseStrength, SubtractiveNoiseStrength, EdgeTaperPower, FireThreshold, FireSoftness;
float Distortion, DistortionScale, TongueStrength, CoreNoiseStrength, RightFadeStart, RightFadeExponent;
float2 NoiseScale, DetailScale;
float3 FireColor, CoreColor;
float Seed;

// Only the one-time bake runs the five-octave calculation.
float RawFBM(float2 p)
{
    float value = 0;
    float amplitude = .5;
    [unroll] for (int i = 0; i < 5; i++)
    {
        value += tex2D(Source, (p + .5) / 256).r * amplitude;
        p = mul(float2x2(.8, -.6, .6, .8), p) * 2.03 + float2(17.1, 9.2);
        amplitude *= .5;
    }
    return value / .96875;
}

float4 BakeNoise(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float2 p = uv * 256 - .5;
    float2 blend = uv * uv * (3 - 2 * uv);
    // Periodic blend prevents visible seams as the animated UV crosses the lookup boundary.
    float a = RawFBM(p);
    float b = RawFBM(p - float2(256, 0));
    float c = RawFBM(p - float2(0, 256));
    float d = RawFBM(p - float2(256, 256));
    float value = lerp(lerp(a, b, blend.x), lerp(c, d, blend.x), blend.y);
    return float4(value, value, value, 1);
}

float FBM(float2 p)
{
    // One lookup instead of five texture samples plus octave transforms, per FBM query.
    return tex2D(Source, (p + .5) / 256).r;
}

float4 NoisePass(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float split = smoothstep(StartStraightLength, StartStraightLength + max(StartTransition,.0001), uv.x);
    float centerNoise = FBM(float2(uv.x * DistortionScale - Time * FlowSpeed, Seed + EvolutionTime)) * 2 - 1;
    float distanceY = uv.y - (.5 + (BeamOffset + centerNoise * Distortion) * split);
    float normalizedY = distanceY / max(Width,.0001);
    float flowX = uv.x - Time * FlowSpeed;
    float2 p = float2(flowX, normalizedY) * NoiseScale + float2(Seed, EvolutionTime);
    float broad = FBM(p);
    float subtractive = FBM(float2(flowX * 1.21, normalizedY) * DetailScale + float2(Seed + 37.2, -EvolutionTime * .73));
    float tongue = FBM(p * float2(.45, 1.6) + float2(11.8, 4.3));
    return float4(broad, subtractive, tongue, distanceY + .5);
}

float3 Beam(float4 data)
{
    float distanceY = abs(data.a - .5);
    float width = Width * lerp(.65, 1.4, data.b);
    float edge = pow(saturate(1 - distanceY / max(width, .0001)), max(EdgeTaperPower,.001));
    float field = edge + data.r * AdditiveNoiseStrength - data.g * SubtractiveNoiseStrength + pow(saturate(data.r*1.25),2)*TongueStrength*edge;
    float fire = smoothstep(FireThreshold, FireThreshold + max(FireSoftness,max(fwidth(field),.001)), field);
    fire *= smoothstep(0, .2, saturate(1 - distanceY / (width * 1.8)));
    float halo = exp(-3 * distanceY / max(GlowWidth,.0001)) * lerp(.6, 1, data.r);
    float coreWidth = CoreWidth * lerp(1, lerp(.55, 1.45, data.r), CoreNoiseStrength);
    float core = (1 - smoothstep(coreWidth, coreWidth + max(CoreSoftness, max(fwidth(distanceY),.0001)), distanceY)) * lerp(1, .65 + data.r * .7, CoreNoiseStrength);
    return float3(fire, halo, core);
}

float4 Composite(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float3 shape = Beam(tex2D(Source, uv)) + Beam(tex2D(Second, uv));
    // Inspector colors are not numerically visible; preserve original shader colors.
    float3 glow = FireColor * (shape.r + shape.g * .35) * Intensity * Opacity;
    glow *= min(1, max(GlowMaxBrightness,0) / max(max(glow.r, max(glow.g, glow.b)), .00001));
    float3 core = CoreColor * shape.b * CoreIntensity * Intensity * Opacity;
    float start=min(RightFadeStart,.9999);
    float t = saturate((uv.x - start) / (1-start));
    float exponent=max(RightFadeExponent,.01);
    float endValue = exp(-exponent);
    float fade = saturate((exp(-exponent * t) - endValue) / (1 - endValue));
    fade *= smoothstep(0, .015, uv.x);
    float3 radiance = (glow + core) * fade;
    float coverage = saturate(shape.r + shape.g * .35 + shape.b) * fade;
    coverage *= saturate(max(radiance.r, max(radiance.g, radiance.b)));
    // Premultiplied coverage for the base alpha pass; the second draw suppresses alpha only.
    return float4(radiance * coverage, coverage);
}

technique FireBeam
{
    pass BakeNoise { PixelShader = compile ps_3_0 BakeNoise(); }
    pass Noise { PixelShader = compile ps_3_0 NoisePass(); }
    pass Composite { PixelShader = compile ps_3_0 Composite(); }
}
