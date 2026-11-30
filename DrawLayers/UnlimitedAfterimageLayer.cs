using System;
using System.Collections.Generic;
using CAmod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace CAmod.DrawLayers
{
    public sealed class UnlimitedAfterimageLayer : PlayerDrawLayer
    {
        private readonly List<DrawData> afterimages = new();
        public override Position GetDefaultPosition() => new AfterParent(PlayerDrawLayers.LastVanillaLayer);
        public override bool GetDefaultVisibility(PlayerDrawSet drawInfo)
        {
            var player = drawInfo.drawPlayer;
            var settings = player.GetModPlayer<UnlimitedPlayer>();
            return drawInfo.shadow == 0f && !player.dead && !player.invis
                && settings.Active && settings.sssTrailEnabled;
        }

        private static float Safe(float value, float fallback, float minimum, float maximum)
            => float.IsFinite(value) ? Math.Clamp(value, minimum, maximum) : fallback;

        protected override void Draw(ref PlayerDrawSet drawInfo)
        {
            var player = drawInfo.drawPlayer;
            var settings = player.GetModPlayer<UnlimitedPlayer>();
            Vector2 backward = player.oldPosition - player.position;
            if (!float.IsFinite(backward.X) || !float.IsFinite(backward.Y)
                || backward.LengthSquared() > MathF.Pow(Safe(settings.sssTrailTeleportCutoff, 256f, 1f, 10000f), 2f)) return;
            float speed = player.velocity.Length();
            float minimumSpeed = Safe(settings.sssTrailMinSpeed, .1f, 0f, 100f);
            float referenceSpeed = Safe(settings.sssTrailSpeedReference, 8f, minimumSpeed + .001f, 1000f);
            float strength = MathF.Pow(Math.Clamp((speed - minimumSpeed) / (referenceSpeed - minimumSpeed), 0f, 1f),
                Safe(settings.sssTrailSpeedPower, 5f / 3f, .01f, 10f));
            if (settings.sssTrailFadeWithSpeed && strength <= 0f) return;
            if (backward.LengthSquared() <= .0001f) backward = -player.velocity;
            if (backward.LengthSquared() <= .0001f) backward = new Vector2(-player.direction, 0f);
            backward.Normalize();

            int count = Math.Clamp(settings.sssTrailCount, 0, 32);
            int originalCount = drawInfo.DrawDataCache.Count;
            if (count == 0 || originalCount == 0) return;
            float nearDistance = Safe(settings.sssTrailStartDistance, 4f, 0f, 2000f);
            float farDistance = Safe(settings.sssTrailLength, 48f, nearDistance, 4000f);
            float nearScale = Safe(settings.sssTrailScaleNear, 1f, .01f, 5f);
            float farScale = Safe(settings.sssTrailScaleFar, .6f, .01f, 5f);
            float nearOpacity = Safe(settings.sssTrailOpacityNear, .18f, 0f, 1f);
            float farOpacity = Safe(settings.sssTrailOpacityFar, .03f, 0f, 1f);
            float opacityPower = Safe(settings.sssTrailFadePower, 1f, .01f, 10f);
            float colorPower = Safe(settings.sssTrailColorPower, 1f, .01f, 10f);
            float scalePower = Safe(settings.sssTrailScalePower, 1f, .01f, 10f);
            Vector2 pivot = drawInfo.Position - Main.screenPosition + player.Size * .5f;
            Vector2 offset = new(Safe(settings.sssTrailOffsetX, 0f, -1000f, 1000f),
                Safe(settings.sssTrailOffsetY, 0f, -1000f, 1000f));
            afterimages.Clear();
            // Read only the original cache; never recursively duplicate our own afterimages.
            for (int i = count - 1; i >= 0; i--)
            {
                float t = count == 1 ? 0f : i / (float)(count - 1);
                float scale = MathHelper.Lerp(nearScale, farScale, MathF.Pow(t, scalePower));
                float opacity = MathHelper.Lerp(nearOpacity, farOpacity, MathF.Pow(t, opacityPower));
                if (settings.sssTrailFadeWithSpeed) opacity *= strength;
                float distance = MathHelper.Lerp(nearDistance, farDistance, t);
                if (settings.sssTrailLengthWithSpeed) distance *= strength;
                Color color = Color.Lerp(settings.sssTrailColorNear, settings.sssTrailColorFar, MathF.Pow(t, colorPower));
                Vector2 translation = backward * distance + offset;
                for (int j = 0; j < originalCount; j++)
                {
                    DrawData copy = drawInfo.DrawDataCache[j];
                    copy.position = pivot + (copy.position - pivot) * scale + translation;
                    copy.scale *= scale;
                    // Preserve existing visibility/fades but make the new hue independent of room lighting.
                    copy.color = color * opacity * (copy.color.A / 255f);
                    if (!settings.sssTrailPreserveDyeShaders) copy.shader = 0;
                    afterimages.Add(copy);
                }
            }
            drawInfo.DrawDataCache.InsertRange(0, afterimages);
            afterimages.Clear();
        }
    }
}
