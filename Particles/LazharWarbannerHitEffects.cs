using System;
using CAmod.Players;
using CalamityMod.Dusts;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace CAmod.Particles;

internal static class LazharWarbannerHitEffects
{
    internal static Vector2 ImpactPoint(Rectangle box, Vector2 origin, Vector2 direction, float length, float halfWidth)
    {
        direction = direction.SafeNormalize(Vector2.UnitX);
        Vector2 minimum = box.TopLeft();
        Vector2 maximum = box.BottomRight();
        // Use the unexpanded NPC rectangle first: this is the exact center-ray entry point.
        if (IntersectBox(origin, direction, minimum, maximum, length, out float distance))
            return SurfacePoint(origin + direction * distance, minimum, maximum);

        // A thick beam may graze an NPC even when its center ray misses it.
        Vector2 padding = new(Math.Max(0, halfWidth));
        if (IntersectBox(origin, direction, minimum - padding, maximum + padding, length, out distance))
            return SurfacePoint(origin + direction * distance, minimum, maximum);
        return SurfacePoint(origin, minimum, maximum);
    }

    private static bool IntersectBox(Vector2 origin, Vector2 direction, Vector2 minimum, Vector2 maximum,
        float length, out float distance)
    {
        float near = float.NegativeInfinity, far = float.PositiveInfinity;
        distance = 0;
        if (!ClipAxis(origin.X, direction.X, minimum.X, maximum.X, ref near, ref far)
            || !ClipAxis(origin.Y, direction.Y, minimum.Y, maximum.Y, ref near, ref far)
            || far < 0 || near > Math.Max(0, length)) return false;
        // If the ray starts inside, use its exit surface instead.
        distance = near >= 0 ? near : Math.Min(far, Math.Max(0, length));
        return true;
    }

    private static bool ClipAxis(float origin, float direction, float minimum, float maximum, ref float near, ref float far)
    {
        if (Math.Abs(direction) < .000001f) return origin >= minimum && origin <= maximum;
        float a = (minimum - origin) / direction;
        float b = (maximum - origin) / direction;
        near = Math.Max(near, Math.Min(a, b));
        far = Math.Min(far, Math.Max(a, b));
        return near <= far;
    }

    private static Vector2 SurfacePoint(Vector2 point, Vector2 minimum, Vector2 maximum)
    {
        point = Vector2.Clamp(point, minimum, maximum);
        // Also guarantees a surface position if a short beam ends entirely inside the box.
        float best = point.X - minimum.X;
        int edge = 0;
        if (maximum.X - point.X < best) { best = maximum.X - point.X; edge = 1; }
        if (point.Y - minimum.Y < best) { best = point.Y - minimum.Y; edge = 2; }
        if (maximum.Y - point.Y < best) edge = 3;
        if (edge == 0) point.X = minimum.X;
        else if (edge == 1) point.X = maximum.X;
        else if (edge == 2) point.Y = minimum.Y;
        else point.Y = maximum.Y;
        return point;
    }

    internal static void Emit(NPC target, Vector2 position, Vector2 direction, YharonFireBeamPlayer s)
    {
        if (Main.dedServ || !s.LazharWarbannerHitEnabled) return;
        direction = direction.SafeNormalize(Vector2.UnitX);
        float radius = Math.Max(target.width, target.height) * .5f;
        float sizeMultiplier = 1 + MathHelper.Clamp(radius / 170f, 0, 1);
        float intensity = Math.Clamp(s.LazharWarbannerHitIntensity, 0, 10);
        int lifeMin = Math.Clamp(s.LazharWarbannerHitLifetimeMin, 1, 3600);
        int lifeMax = Math.Clamp(s.LazharWarbannerHitLifetimeMax, lifeMin, 3600);
        float speedMin = Math.Max(0, Math.Min(s.LazharWarbannerHitSpeedMin, s.LazharWarbannerHitSpeedMax));
        float speedMax = Math.Max(speedMin, Math.Max(s.LazharWarbannerHitSpeedMin, s.LazharWarbannerHitSpeedMax));
        float scaleMin = Math.Max(0, s.LazharWarbannerHitScaleMin);
        float scaleMax = Math.Max(scaleMin, s.LazharWarbannerHitScaleMax);
        Lighting.AddLight(position, Color.Gold.ToVector3() * .3f * intensity);
        for (int i = 0; i < Math.Clamp(s.LazharWarbannerHitCount, 0, 128); i++)
        {
            Color color = Color.Lerp(s.LazharWarbannerHitColorA, s.LazharWarbannerHitColorB, Main.rand.NextFloat());
            float speed = Main.rand.NextFloat(speedMin, speedMax) * intensity * sizeMultiplier;
            Vector2 endVelocity = direction * speed;
            Vector2 velocity = endVelocity.RotatedByRandom(s.LazharWarbannerHitSpread * intensity);
            LazharWarbannerGpuSystem.Emit(position, velocity, endVelocity, Main.rand.Next(lifeMin, lifeMax + 1),
                Main.rand.NextFloat(scaleMin, scaleMax) * sizeMultiplier, color * Math.Clamp(s.LazharWarbannerHitOpacity, 0, 1),
                s.LazharWarbannerHitStretch, s.LazharWarbannerHitShrinkSpeed, s.LazharWarbannerHitVelocityConvergence);
            if (Main.rand.NextFloat() < s.LazharWarbannerHitDustChance)
            {
                float minimum = Math.Max(0, s.LazharWarbannerHitDustScaleMin);
                float maximum = Math.Max(minimum, s.LazharWarbannerHitDustScaleMax);
                Dust dust = Dust.NewDustPerfect(position, ModContent.DustType<LightDust>(), velocity,
                    0, color, Main.rand.NextFloat(minimum, maximum) * Math.Min(sizeMultiplier, 1.3f));
                dust.noGravity = true;
                dust.noLightEmittence = true;
            }
        }
    }
}
