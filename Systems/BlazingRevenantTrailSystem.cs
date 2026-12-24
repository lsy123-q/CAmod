using System;
using System.Collections.Generic;
using CAmod.Players;
using CAmod.Projectiles;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace CAmod.Systems;

public sealed class BlazingRevenantTrailSystem : ModSystem
{
    private sealed class Tail
    {
        internal Vector2[] Points;
        internal Color[] Colors;
        internal float[] Distances;
        internal float Rotation, Scale, Stretch;
        internal int Frame, FrameCounter, Duration;
        internal ulong SpawnTick;
    }

    private static readonly List<Tail> tails = new();
    internal static bool Active => tails.Count > 0;

    internal static void Detach(Projectile projectile, fire flame, float opacity)
    {
        if (Main.dedServ || opacity <= 0 || projectile.owner < 0 || projectile.owner >= Main.maxPlayers) return;
        int duration = Math.Clamp(Main.player[projectile.owner].GetModPlayer<BlazingRevenantPlayer>()
            .BlazingRevenantTrailFadeTicks, 0, 600);
        if (duration == 0) return;
        var points = new List<Vector2>();
        var colors = new List<Color>();
        var distances = new List<float>();
        float distance = 0;
        for (int i = 1; i < projectile.oldPos.Length; i++)
        {
            Vector2 old = projectile.oldPos[i];
            if (old == Vector2.Zero) break;
            Vector2 point = old + projectile.Size * .5f;
            if (points.Count > 0)
            {
                float step = Vector2.Distance(points[^1], point);
                if (step > 240f) break;
                distance += step;
            }
            points.Add(point);
            distances.Add(distance);
            float progress = i / (float)(projectile.oldPos.Length - 1);
            colors.Add(flame.GetGradientColor(progress) * (.8f * (1f - progress) * opacity));
        }
        if (points.Count < 2 || distance <= .001f) return;
        if (tails.Count >= 512) tails.RemoveAt(0);
        tails.Add(new Tail { Points = points.ToArray(), Colors = colors.ToArray(), Distances = distances.ToArray(),
            Rotation = projectile.rotation, Scale = projectile.scale, Stretch = projectile.localAI[0],
            Frame = projectile.frame, FrameCounter = projectile.frameCounter,
            Duration = duration, SpawnTick = Main.GameUpdateCount });
    }

    public override void PostUpdateEverything()
    {
        for (int i = tails.Count - 1; i >= 0; i--)
            if (Main.GameUpdateCount - tails[i].SpawnTick >= (ulong)tails[i].Duration) tails.RemoveAt(i);
    }

    // Shared by the normal alpha pass and the isolated bloom capture; snapshots never move.
    internal static void Draw()
    {
        if (!Active) return;
        Texture2D body = ModContent.Request<Texture2D>("CAmod/Projectiles/fire").Value;
        Texture2D head = ModContent.Request<Texture2D>("CAmod/Projectiles/fire_head").Value;
        int frameHeight = body.Height / 5;
        Vector2 origin = new(body.Width / 2f, frameHeight * .85f);
        foreach (Tail tail in tails)
        {
            float remaining = Math.Clamp(1f - (Main.GameUpdateCount - tail.SpawnTick) / (float)tail.Duration, 0f, 1f);
            float visibleLength = tail.Distances[^1] * remaining;
            if (remaining <= 0f) continue;
            // Continue the source animation phase using game ticks, not render-pass count.
            // Both the normal draw and bloom capture therefore use the same animation frame.
            ulong elapsed = Main.GameUpdateCount - tail.SpawnTick;
            int animatedFrame = (tail.Frame + (int)((elapsed + (ulong)tail.FrameCounter) / 4UL % 5UL)) % 5;
            Rectangle frame = new(0, frameHeight * animatedFrame, body.Width, frameHeight);
            for (int i = 0; i < tail.Points.Length; i++)
            {
                float previousDistance = i == 0 ? 0f : tail.Distances[i - 1];
                if (previousDistance > visibleLength) break;
                float coverage = i == 0 ? remaining : Math.Clamp(
                    (visibleLength - previousDistance) / Math.Max(.001f, tail.Distances[i] - previousDistance), 0f, 1f);
                Vector2 point = i == 0 ? tail.Points[0] : Vector2.Lerp(tail.Points[i - 1], tail.Points[i], coverage);
                float progress = (i + 1f) / tail.Points.Length;
                float scale = tail.Scale * (1f - progress * progress / 4f);
                Color color = tail.Colors[i] * coverage;
                Main.spriteBatch.Draw(body, point - Main.screenPosition, frame, color, tail.Rotation, origin,
                    new Vector2(scale, scale * tail.Stretch), SpriteEffects.None, .1f);
                Main.spriteBatch.Draw(head, point - Main.screenPosition, frame, color, tail.Rotation, origin,
                    new Vector2(scale), SpriteEffects.None, 0f);
            }
        }
    }

    public override void OnWorldUnload() => tails.Clear();
    public override void Unload() => tails.Clear();
}
