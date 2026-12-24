using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

using CAmod.Projectiles;
using Terraria;
using Terraria.ModLoader;

namespace CAmod.Particles;
// oldPos supplies control points; a Catmull-Rom spline is tessellated into a tapered triangle strip.
internal sealed class PrometheusRibbon
{
    private readonly Vector2[] controls = new Vector2[129];
    internal readonly Vector2[] Points = new Vector2[512];
    internal readonly float[] Widths = new float[512];
    internal readonly float[] Alphas = new float[512];
    private readonly VertexPositionColor[] vertices = new VertexPositionColor[1024];
    private readonly short[] indices = new short[3066];
    internal int Count;
    internal bool Visible;
    private float cullMargin = 500f;
    internal static float WidthProfile(float t, float peak, float frontPower, float tailPower,
        float headRatio, float tailRatio)
    {
        t = MathHelper.Clamp(t, 0, 1);
        if (t == 0f) return headRatio;
        return peak > 0f && t <= peak
            ? MathHelper.Lerp(headRatio, 1f, MathF.Pow(MathF.Sin(t / peak * MathHelper.PiOver2), frontPower))
            : MathHelper.Lerp(tailRatio, 1f, MathF.Pow((1f - t) / (1f - peak), tailPower));
    }
    internal static Vector2 SplinePoint(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t, float strength)
        => Vector2.Lerp(Vector2.Lerp(b, c, t), Vector2.CatmullRom(a, b, c, d, t), strength);
    internal static Vector2 HeadControl(Vector2 head, Vector2 next, Vector2 heading, float alignment)
        => Vector2.Lerp(head * 2f - next,
            next + heading * (2f * Vector2.Distance(head, next)), alignment);

    internal void Build(Projectile projectile)
    {
        Count = 0; Visible = false;
        if (!PrometheusSettings.PrometheusRibbonEnabled) return;
        float expiry = PrometheusMaskSystem.ExpireScale(projectile);
        float maxLength = Safe(PrometheusSettings.PrometheusRibbonMaxLength, 550, 1, 4000)
            * MathF.Pow(expiry, Safe(PrometheusSettings.PrometheusRibbonExpireLengthPower, 1, .01f, 10));
        if (maxLength < .01f) return;
        Vector2 heading = projectile.velocity.SafeNormalize(Vector2.UnitX);
        Vector2 offset = heading * Safe(PrometheusSettings.PrometheusRibbonOffsetAlongAim, 0, -500, 500)
            + new Vector2(0, Safe(PrometheusSettings.PrometheusRibbonOffsetY, 0, -500, 500));
        controls[0] = DivineRetributionSpear.VisualPivot(projectile) + offset;
        int controlCount = 1;
        float length = 0;
        int history = Math.Min(Math.Clamp(PrometheusSettings.PrometheusRibbonHistoryLength, 3, 128), projectile.oldPos.Length);
        float breakDistance = Safe(PrometheusSettings.PrometheusRibbonBreakDistance, 240, 1, 4000);
        for (int i = 0; i < history; i++)
        {
            if (projectile.oldPos[i] == Vector2.Zero) break;
            Vector2 next = projectile.oldPos[i] + projectile.Size * .5f + offset;
            if (!float.IsFinite(next.X) || !float.IsFinite(next.Y)) break;
            Vector2 previous = controls[controlCount - 1];
            float distance = Vector2.Distance(previous, next);
            if (distance > breakDistance) break;
            if (distance < .01f) continue;
            if (length + distance >= maxLength)
            { controls[controlCount++] = Vector2.Lerp(previous, next, (maxLength - length) / distance); break; }
            controls[controlCount++] = next;
            length += distance;
        }
        if (controlCount < 2) return;
        Count = Math.Clamp(PrometheusSettings.PrometheusRibbonSamples, 4, 512);
        float peak = Safe(PrometheusSettings.PrometheusRibbonBulgePosition, 0f, 0f, .99f);
        float frontPower = Safe(PrometheusSettings.PrometheusRibbonFrontRoundPower, .5f, .01f, 10);
        float minSpeed = Safe(PrometheusSettings.PrometheusRibbonTaperSpeedMin, 0, 0, 10000);
        float maxSpeed = Safe(PrometheusSettings.PrometheusRibbonTaperSpeedMax, 38, minSpeed + .001f, 10001);
        float speed = projectile.velocity.Length() * projectile.MaxUpdates;
        float speedT = MathHelper.Clamp((speed - minSpeed) / (maxSpeed - minSpeed), 0f, 1f);
        float tailPower = MathHelper.Lerp(
            Safe(PrometheusSettings.PrometheusRibbonSlowTailTaperPower, 8, .01f, 10),
            Safe(PrometheusSettings.PrometheusRibbonTailTaperPower, 3, .01f, 10), speedT);
        float headRatio = Safe(PrometheusSettings.PrometheusRibbonHeadWidthRatio, 0, 0, 1);
        float tailRatio = Safe(PrometheusSettings.PrometheusRibbonTailWidthRatio, 0, 0, 1);
        float width = Safe(PrometheusSettings.PrometheusRibbonWidth, 20, .1f, 1000) * .5f
            * MathF.Pow(expiry, Safe(PrometheusSettings.PrometheusRibbonExpireWidthPower, 1, .01f, 10));
        float opacity = Safe(PrometheusSettings.PrometheusRibbonOpacity, 1, 0, 1);
        float alphaPower = Safe(PrometheusSettings.PrometheusRibbonAlphaTaperPower, 4, 0, 10);
        float strength = Safe(PrometheusSettings.PrometheusRibbonSplineStrength, 1, 0, 1);
        float headAlign = Safe(PrometheusSettings.PrometheusRibbonHeadTangentAlign, 1, 0, 1);
        float margin = Safe(PrometheusSettings.PrometheusRibbonCullMargin, 500, 0, 4000) + width;
        cullMargin = margin;
        for (int i = 0; i < Count; i++)
        {
            float t = i / (float)(Count - 1);
            float u = t * (controlCount - 1);
            int segment = Math.Min((int)u, controlCount - 2);
            float local = u - segment;
            Vector2 b = controls[segment], c = controls[segment + 1];
            Vector2 a = segment == 0 ? HeadControl(b, c, heading, headAlign) : controls[segment - 1];
            Vector2 d = segment + 2 >= controlCount ? c * 2f - b : controls[segment + 2];
            Points[i] = SplinePoint(a, b, c, d, local, strength);
            Widths[i] = width * WidthProfile(t, peak, frontPower, tailPower, headRatio, tailRatio);
            Alphas[i] = opacity * (alphaPower == 0 ? 1 : MathF.Pow(1f - t, alphaPower));
            if (Main.dedServ) { Visible = true; continue; }
            Vector2 screen = Vector2.Transform(Points[i] - Main.screenPosition, Main.GameViewMatrix.TransformationMatrix);
            if (screen.X >= -margin && screen.X <= Main.screenWidth + margin && screen.Y >= -margin && screen.Y <= Main.screenHeight + margin)
                Visible = true;
        }
    }
    internal PrometheusRibbon Snapshot()
    {
        var copy = new PrometheusRibbon { Count = Count, Visible = Visible, cullMargin = cullMargin };
        Array.Copy(Points, copy.Points, Count); Array.Copy(Widths, copy.Widths, Count); Array.Copy(Alphas, copy.Alphas, Count);
        return copy;
    }
    internal static Matrix MaskProjection(int width, int height)
        => Matrix.CreateOrthographicOffCenter(0, width, height, 0, -1, 1);
    internal void Draw(GraphicsDevice device, BasicEffect effect, Matrix maskTransform, float fade = 1)
    {
        if (Count < 2 || fade <= 0) return;
        Visible = false;
        for (int i = 0; i < Count; i++)
        {
            Vector2 screen = Vector2.Transform(Points[i] - Main.screenPosition, Main.GameViewMatrix.TransformationMatrix);
            if (screen.X >= -cullMargin && screen.X <= Main.screenWidth + cullMargin
                && screen.Y >= -cullMargin && screen.Y <= Main.screenHeight + cullMargin)
            { Visible = true; break; }
        }
        if (!Visible) return;
        for (int i = 0; i < Count; i++)
        {
            Vector2 direction = (Points[Math.Min(i + 1, Count - 1)] - Points[Math.Max(0, i - 1)]).SafeNormalize(Vector2.UnitX);
            Vector2 side = new Vector2(-direction.Y, direction.X) * Widths[i];
            Color color = Color.White * (Alphas[i] * fade);
            vertices[i * 2] = new VertexPositionColor(new Vector3(Points[i] - side - Main.screenPosition, 0), color);
            vertices[i * 2 + 1] = new VertexPositionColor(new Vector3(Points[i] + side - Main.screenPosition, 0), color);
            if (i == Count - 1) continue;
            int v = i * 2, j = i * 6;
            indices[j] = (short)v; indices[j + 1] = (short)(v + 1); indices[j + 2] = (short)(v + 2);
            indices[j + 3] = (short)(v + 1); indices[j + 4] = (short)(v + 3); indices[j + 5] = (short)(v + 2);
        }
        // Match the SpriteBatch that wrote the spear into this exact mask target.
        // Metaball targets may be padded and their transform is not the world camera zoom.
        effect.View = maskTransform;
        effect.Projection = MaskProjection(device.Viewport.Width, device.Viewport.Height);
        foreach (var pass in effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            device.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, vertices, 0, Count * 2,
                indices, 0, (Count - 1) * 2);
        }
    }
    private static float Safe(float value, float fallback, float min, float max)
        => PrometheusMaskSystem.Safe(value, fallback, min, max);
}
public sealed class PrometheusRibbonSystem : ModSystem
{
    private sealed class Detached { internal PrometheusRibbon Ribbon; internal int Time, Duration; internal float Power; }
    private static readonly List<Detached> detached = new();
    private static BasicEffect effect;
    internal static bool HasDetached => detached.Count > 0;
    internal static void Detach(Projectile projectile)
    {
        if (Main.dedServ || projectile.ModProjectile is not DivineRetributionSpear spear) return;

        spear.Ribbon.Build(projectile);
        if (spear.Ribbon.Count < 2) return;
        int duration = Math.Clamp(PrometheusSettings.PrometheusRibbonDetachFadeTicks, 1, 300);
        if (detached.Count >= 512) detached.RemoveAt(0);
        detached.Add(new Detached { Ribbon = spear.Ribbon.Snapshot(), Time = duration, Duration = duration,
            Power = PrometheusMaskSystem.Safe(PrometheusSettings.PrometheusRibbonDetachFadePower, 1, .01f, 10) });
    }
    public override void PostUpdateEverything()
    {
        for (int i = detached.Count - 1; i >= 0; i--)
            if (--detached[i].Time <= 0) detached.RemoveAt(i);
    }
    internal static void Draw(Matrix maskTransform)
    {
        var device = Main.graphics.GraphicsDevice;
        effect ??= new BasicEffect(device) { VertexColorEnabled = true, TextureEnabled = false, World = Matrix.Identity };
        var rasterizer = device.RasterizerState; var blend = device.BlendState; var depth = device.DepthStencilState;
        try
        {
            device.RasterizerState = RasterizerState.CullNone;
            device.BlendState = BlendState.AlphaBlend;
            device.DepthStencilState = DepthStencilState.None;
            int type = ModContent.ProjectileType<DivineRetributionSpear>();
            foreach (Projectile projectile in Main.ActiveProjectiles)
            {
                if (projectile.type != type || projectile.ModProjectile is not DivineRetributionSpear spear) continue;
                spear.Ribbon.Build(projectile);
                spear.Ribbon.Draw(device, effect, maskTransform);
            }
            foreach (var tail in detached)
                tail.Ribbon.Draw(device, effect, maskTransform, MathF.Pow(tail.Time / (float)tail.Duration, tail.Power));
        }
        finally { device.RasterizerState = rasterizer; device.BlendState = blend; device.DepthStencilState = depth; }
    }
    public override void OnWorldUnload() => detached.Clear();
    public override void Unload()
    {
        detached.Clear(); var old = effect; effect = null;
        if (old != null) Main.QueueMainThreadAction(old.Dispose);
    }
}
