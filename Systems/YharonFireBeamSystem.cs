using CAmod.Internal.ParticleLibrary.Core;
using CAmod.Projectiles;
using CAmod.Players;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace CAmod.Systems;

public sealed class YharonFireBeamSystem : ModSystem
{
    private Asset<Effect> shader;
    private Texture2D noise;
    private RenderTarget2D bakedNoise;
    private RenderTarget2D first, second;
    private readonly List<RenderTarget2D> results = new();
    private readonly Dictionary<int, (int identity, RenderTarget2D image)> images = new();
    private readonly List<Projectile> drawOrder = new(16);
    private bool warm, ready;
    public static Texture2D GetImage(Projectile p) {
        var system=ModContent.GetInstance<YharonFireBeamSystem>();
        return system.images.TryGetValue(p.whoAmI,out var entry) && entry.identity==p.identity ? entry.image : null;
    }

    public override void Load()
    {
        if (Main.dedServ) return;
        shader = ModContent.Request<Effect>("CAmod/Effects/YharonFireBeam", AssetRequestMode.ImmediateLoad);
        Main.OnPreDraw += Prepare;
        On_Main.DrawProjectiles += DrawProjectiles;
    }

    public override void OnWorldLoad() { warm = false; ready = false; images.Clear(); }
    public override void OnWorldUnload() { ready = false; images.Clear(); }

    private void Prepare(GameTime time)
    {
        if (Main.gameMenu) return;
        bool active = false;
        int type = ModContent.ProjectileType<YharonFireBeamTest>();
        foreach (Projectile p in Main.ActiveProjectiles)
            if (p.type == type) { active = true; break; }
        GraphicsDevice device = Main.graphics.GraphicsDevice;
        if (device.IsDisposed) return;
        bool valid = noise != null && !noise.IsDisposed && Valid(bakedNoise) && Valid(first) && Valid(second)
            && results.Count >= 16 && Valid(results[0]);
        if (valid && warm && !active) return;
        var targets = device.GetRenderTargets();
        var viewport = device.Viewport;
        var state = new SpriteBatchState(Main.spriteBatch);
        if (state.BeginCalled) Main.spriteBatch.End();
        try
        {
            if (!valid) Allocate(device);
            var effect = shader.Value;
            images.Clear();
            int slot=0;
            if (!warm)
            {
                var settings=Main.LocalPlayer.GetModPlayer<YharonFireBeamPlayer>();
                Apply(effect, settings, null);
                effect.Parameters["Seed"].SetValue(0f);
                Render(device, bakedNoise, first, "Noise", SamplerState.LinearWrap);
                effect.Parameters["Seed"].SetValue(83.7f);
                Render(device, bakedNoise, second, "Noise", SamplerState.LinearWrap);
                effect.Parameters["SecondTexture"].SetValue(second);
                foreach(var target in results) Render(device, first, target, "Composite", SamplerState.LinearClamp);
                warm=true;
            }
            foreach (Projectile p in Main.ActiveProjectiles)
            {
                if(p.type!=type || p.ModProjectile is not YharonFireBeamTest beam) continue;
                // Avoid rendering beams whose full bounding circle is outside the view.
                float radius=System.Math.Max(beam.Settings.YharonFireBeamLength,beam.Settings.YharonFireBeamHeight)*p.scale;
                Vector2 screen=p.Center-Main.screenPosition;
                if(screen.X < -radius || screen.X > Main.screenWidth+radius || screen.Y < -radius || screen.Y > Main.screenHeight+radius) continue;
                if(slot==results.Count) results.Add(Target(device));
                Apply(effect,beam.Settings,beam);
                effect.Parameters["Seed"].SetValue(0f);
                effect.Parameters["BeamOffset"].SetValue(beam.Settings.YharonFireBeamFirstBeamYOffset);
                Render(device,bakedNoise,first,"Noise",SamplerState.LinearWrap);
                effect.Parameters["Seed"].SetValue(83.7f);
                effect.Parameters["BeamOffset"].SetValue(beam.Settings.YharonFireBeamSecondBeamYOffset);
                Render(device,bakedNoise,second,"Noise",SamplerState.LinearWrap);
                effect.Parameters["SecondTexture"].SetValue(second);
                Render(device,first,results[slot],"Composite",SamplerState.LinearClamp);
                images[p.whoAmI]=(p.identity,results[slot++]);
            }
            ready=true;
        }
        finally
        {
            if (new SpriteBatchState(Main.spriteBatch).BeginCalled) Main.spriteBatch.End();
            device.SetRenderTargets(targets);
            device.Viewport = viewport;
            if (state.BeginCalled) SpriteBatchState.Apply(Main.spriteBatch, in state);
        }
    }

    private void DrawProjectiles(On_Main.orig_DrawProjectiles orig, Main self)
    {
        orig(self);
        if (Main.gameMenu) return;
        drawOrder.Clear();
        int type = ModContent.ProjectileType<YharonFireBeamTest>();
        foreach (Projectile p in Main.ActiveProjectiles)
            if (p.type == type && GetImage(p) != null) drawOrder.Add(p);
        drawOrder.Sort(static (a, b) =>
        {
            int order = a.timeLeft.CompareTo(b.timeLeft);
            return order != 0 ? order : a.whoAmI.CompareTo(b.whoAmI);
        });
        var state = new SpriteBatchState(Main.spriteBatch);
        if (state.BeginCalled) Main.spriteBatch.End();
        try
        {
            global::CAmod.Particles.YharonBeamStarSystem.DrawBehindBeams();
            if (drawOrder.Count > 0)
            {
                Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                    SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone,
                    null, Main.GameViewMatrix.TransformationMatrix);
                foreach (Projectile p in drawOrder)
                {
                    var beam = (YharonFireBeamTest)p.ModProjectile;
                    beam.DrawVisuals(false);
                    beam.DrawVisuals(true);
                }
                Main.spriteBatch.End();
            }
            global::CAmod.Particles.YharonBeamStarSystem.DrawInFrontOfBeams();
            global::CAmod.Particles.LazharWarbannerV3System.Draw();
        }
        finally
        {
            if (new SpriteBatchState(Main.spriteBatch).BeginCalled) Main.spriteBatch.End();
            if (state.BeginCalled) SpriteBatchState.Apply(Main.spriteBatch, in state);
        }
    }

    private static void Apply(Effect effect,YharonFireBeamPlayer s,YharonFireBeamTest beam)
    {
        float age=beam?.Age ?? 0;
        effect.Parameters["Time"].SetValue(age/60f);
        effect.Parameters["EvolutionTime"].SetValue(beam?.EvolutionTime ?? 0f);
        effect.Parameters["BeamOffset"].SetValue(s.YharonFireBeamFirstBeamYOffset);
        effect.Parameters["Intensity"].SetValue(s.YharonFireBeamIntensity);
        effect.Parameters["Opacity"].SetValue(s.YharonFireBeamOpacity);
        effect.Parameters["Width"].SetValue(s.YharonFireBeamWidth);
        effect.Parameters["CoreWidth"].SetValue(s.YharonFireBeamCoreWidth);
        effect.Parameters["CoreSoftness"].SetValue(s.YharonFireBeamCoreSoftness);
        effect.Parameters["GlowWidth"].SetValue(s.YharonFireBeamGlowWidth);
        effect.Parameters["StartStraightLength"].SetValue(s.YharonFireBeamStartStraightLength);
        effect.Parameters["StartTransition"].SetValue(s.YharonFireBeamStartTransition);
        effect.Parameters["FlowSpeed"].SetValue(s.YharonFireBeamFlowSpeed);
        effect.Parameters["SubtractiveNoiseStrength"].SetValue(s.YharonFireBeamSubtractiveNoiseStrength);
        effect.Parameters["EdgeTaperPower"].SetValue(s.YharonFireBeamEdgeTaperPower);
        effect.Parameters["FireThreshold"].SetValue(s.YharonFireBeamFireThreshold);
        effect.Parameters["FireSoftness"].SetValue(s.YharonFireBeamFireSoftness);
        effect.Parameters["Distortion"].SetValue(s.YharonFireBeamDistortion);
        effect.Parameters["DistortionScale"].SetValue(s.YharonFireBeamDistortionScale);
        effect.Parameters["TongueStrength"].SetValue(s.YharonFireBeamTongueStrength);
        effect.Parameters["CoreNoiseStrength"].SetValue(s.YharonFireBeamCoreNoiseStrength);
        effect.Parameters["RightFadeStart"].SetValue(s.YharonFireBeamRightFadeStart);
        effect.Parameters["RightFadeExponent"].SetValue(s.YharonFireBeamRightFadeExponent);
        effect.Parameters["CoreIntensity"].SetValue(s.YharonFireBeamCoreIntensity * YharonFireBeamTest.Fade(age,s.YharonFireBeamCoreFadeStartTicks,s.YharonFireBeamCoreFadeDurationTicks,s.YharonFireBeamFadePower));
        effect.Parameters["AdditiveNoiseStrength"].SetValue(s.YharonFireBeamAdditiveNoiseStrength * YharonFireBeamTest.Fade(age,s.YharonFireBeamAdditiveNoiseFadeStartTicks,s.YharonFireBeamAdditiveNoiseFadeDurationTicks,s.YharonFireBeamAdditiveNoiseFadePower));
        effect.Parameters["GlowMaxBrightness"].SetValue(s.YharonFireBeamGlowMaxBrightness * YharonFireBeamTest.Fade(age,s.YharonFireBeamGlowFadeStartTicks,s.YharonFireBeamGlowFadeDurationTicks,s.YharonFireBeamFadePower));
        effect.Parameters["NoiseScale"].SetValue(s.YharonFireBeamNoiseScale);
        effect.Parameters["DetailScale"].SetValue(s.YharonFireBeamDetailScale);
        effect.Parameters["FireColor"].SetValue(s.YharonFireBeamFireColor.ToVector3());
        effect.Parameters["CoreColor"].SetValue(s.YharonFireBeamCoreColor.ToVector3());
    }

    private static bool Valid(RenderTarget2D target) => target != null && !target.IsDisposed && !target.IsContentLost;

    private void Render(GraphicsDevice device, Texture2D input, RenderTarget2D output, string pass, SamplerState sampler)
    {
        // Unbind prior inputs before reusing any texture as an output.
        device.Textures[0] = null;
        device.Textures[1] = null;
        device.SetRenderTarget(output);
        device.Clear(Color.Transparent);
        Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.Opaque, sampler,
            DepthStencilState.None, RasterizerState.CullNone);
        shader.Value.CurrentTechnique.Passes[pass].Apply();
        Main.spriteBatch.Draw(input, new Rectangle(0, 0, output.Width, output.Height), Color.White);
        Main.spriteBatch.End();
    }

    private void Allocate(GraphicsDevice device)
    {
        Dispose();
        noise = new Texture2D(device, 256, 256);
        var pixels = new Color[256 * 256];
        var random = new System.Random(41723);
        for (int i = 0; i < pixels.Length; i++)
        {
            byte value = (byte)random.Next(256);
            pixels[i] = new Color(value, value, value, (byte)255);
        }
        noise.SetData(pixels);
        // Prewarm the complete FBM field once, shared by all beams and owners.
        bakedNoise = new RenderTarget2D(device, 2048, 2048, false, SurfaceFormat.Color, DepthFormat.None);
        Render(device, noise, bakedNoise, "BakeNoise", SamplerState.LinearWrap);
        first = Target(device); second = Target(device);
        for(int i=0;i<16;i++) results.Add(Target(device));
        warm = ready = false;
    }
    private static RenderTarget2D Target(GraphicsDevice device) =>
        new(device, 1024, 256, false, SurfaceFormat.HalfVector4, DepthFormat.None);
    private void Dispose()
    {
        images.Clear();
        noise?.Dispose(); first?.Dispose(); second?.Dispose();
        bakedNoise?.Dispose();
        foreach(var target in results) target.Dispose();
        results.Clear();
        noise = null; first = second = null;
        bakedNoise = null;
    }
    public override void Unload()
    {
        if (Main.dedServ) return;
        Main.OnPreDraw -= Prepare;
        On_Main.DrawProjectiles -= DrawProjectiles;
        drawOrder.Clear();
        images.Clear();
        Main.QueueMainThreadAction(Dispose);
        shader = null;
    }
}
