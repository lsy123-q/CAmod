using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using global::CAmod.Internal.ParticleLibrary.Core;
using global::CAmod.Internal.ParticleLibrary.Core.V3;
using global::CAmod.Internal.ParticleLibrary.Core.V3.Interfaces;
using global::CAmod.Internal.ParticleLibrary.Core.V3.Particles;
using ReLogic.Content;
using ReLogic.Graphics;
using Terraria.GameContent;
using Terraria;
using Terraria.ModLoader;

namespace CAmod.Particles
{
    // One V3 renderable preserves whole-number creation order across all digit textures.
    public sealed class UnlimitedDamageTextSystem : ModSystem, IUpdatable, IRenderable
    {
        private sealed class Label
        {
            public bool Pyromancer;
            public CombatText Motion;
            public float Scale;
            public string Text;
            public Vector2 TextSize;
            public int[] Digits;
            public ParticleInfo[] Particles;
        }
        private static readonly int[] Widths = {22,16,20,21,23,20,22,21,22,22};
        private const float GlyphHeight = 37f;
        private static readonly List<Label> Labels = new();
        private static Asset<Texture2D>[] textures;
        public override void OnModLoad()
        {
            if (Main.dedServ) return;
            textures = new Asset<Texture2D>[10];
            for (int i = 0; i < 10; i++)
            {
                textures[i] = ModContent.Request<Texture2D>("CAmod/Particles/UnlimitedDigit" + i);
            }
            ParticleManagerV3.RegisterUpdatable(this);
            // Vanilla combat text is drawn before DrawInterface; render here behind all UI.
            ParticleManagerV3.RegisterRenderable(Layer.BeforeInterface, this);
        }
        public override void Unload()
        {
            Labels.Clear();
            textures = null;
        }
        public static void Spawn(Rectangle hitbox, int damage, global::CAmod.Players.UnlimitedPlayer settings)
        {
            float scale = float.IsFinite(settings.DamageTextScale) ? Math.Clamp(settings.DamageTextScale, .01f, 20f) : .8f;
            var velocity = new Vector2(Main.rand.NextFloat(Math.Min(settings.DamageTextSpeedXMin, settings.DamageTextSpeedXMax),
                Math.Max(settings.DamageTextSpeedXMin, settings.DamageTextSpeedXMax)), settings.DamageTextSpeedY);
            SpawnCore(hitbox, damage, scale, Math.Clamp(settings.DamageTextLifetime, 1, 3600), velocity, false);
        }
        public static void SpawnPyromancer(Rectangle hitbox, int damage)
            => SpawnCore(hitbox, damage, 1f, 40, new Vector2(0f, -4f), true);
        private static void SpawnCore(Rectangle hitbox, int damage, float scale, int lifetime, Vector2 velocity, bool dot)
        {
            if (Main.dedServ || textures == null || damage <= 0) return;
            string text = damage.ToString(CultureInfo.InvariantCulture);
            float width = 0f;
            foreach (char c in text) width += (Widths[c - '0'] - 1) * scale;
            Vector2 textSize = dot ? FontAssets.CombatText[0].Value.MeasureString(text) : new Vector2(width / scale, GlyphHeight);
            if (dot) width = textSize.X * scale;
            // Same spawn region, initial scale/alpha and gravity handling as CombatText.NewText.
            var motion = new CombatText {
                active = true, alpha = 1f, alphaDir = -1, scale = 0f,
                lifeTime = lifetime, dot = dot, velocity = velocity,
                position = new Vector2(hitbox.Center.X - width * .5f,
                    hitbox.Y + hitbox.Height * .25f - textSize.Y * scale * .5f)
            };
            motion.position.X += Main.rand.Next(-(hitbox.Width / 2), hitbox.Width / 2 + 1);
            motion.position.Y += Main.rand.Next(-(hitbox.Height / 2), hitbox.Height / 2 + 1);
            if (Main.LocalPlayer.gravDir == -1f)
            {
                motion.velocity.Y *= -1f;
                motion.position.Y = hitbox.Y + hitbox.Height * .75f + textSize.Y * scale * .5f;
            }
            if (dot) motion.velocity.Y = -4f; // Vanilla dot override runs after gravity handling.
            var label = new Label { Pyromancer = dot, Motion = motion, Scale = scale, Text = text, TextSize = textSize,
                Digits = dot ? Array.Empty<int>() : new int[text.Length], Particles = dot ? Array.Empty<ParticleInfo>() : new ParticleInfo[text.Length] };
            for (int i = 0; i < label.Digits.Length; i++) label.Digits[i] = text[i] - '0';
            if (Labels.Count >= 512) Labels.RemoveAt(0);
            Labels.Add(label);
            UpdateDigits(label);
        }
        private static void UpdateDigits(Label label)
        {
            if (label.Pyromancer) return;
            var motion = label.Motion;
            float totalWidth = 0f;
            foreach (int d in label.Digits) totalWidth += (Widths[d] - 1) * label.Scale;
            // Vanilla draws around the text center while scaling in and out.
            Vector2 center = motion.position + new Vector2(totalWidth, GlyphHeight * label.Scale) * .5f;
            float scale = label.Scale * motion.scale;
            float x = center.X - totalWidth * motion.scale * .5f;
            for (int i = 0; i < label.Digits.Length; i++)
            {
                float w = Widths[label.Digits[i]] * scale;
                label.Particles[i] = new ParticleInfo(new System.Numerics.Vector2(x + w * .5f, center.Y),
                    System.Numerics.Vector2.Zero, motion.rotation, new System.Numerics.Vector2(w, GlyphHeight * scale),
                    new Color(255, 255, 255, (int)(255f * (label.Pyromancer ? 1f : Math.Clamp(motion.alpha, 0f, 1f)))), Math.Max(1, motion.lifeTime));
                x += w - scale;
            }
        }
        public void Update()
        {
            for (int i = Labels.Count - 1; i >= 0; i--)
            {
                var label = Labels[i];
                // Reuse vanilla motion directly: .92 Y damping, .93 X damping,
                // alpha pulse, ten-tick scale-in and scale-out after lifetime expires.
                label.Motion.Update();
                if (!label.Motion.active) { Labels.RemoveAt(i); continue; }
                UpdateDigits(label);
            }
        }
        public void Render()
        {
            if (Labels.Count == 0 || textures == null) return;
            bool fontBatch = false;
            BeginTextBatch(fontBatch);
            // Keep creation order even when switching between native-font and atlas batches.
            foreach (var label in Labels)
            {
                if (fontBatch != label.Pyromancer)
                {
                    Main.spriteBatch.End();
                    fontBatch = label.Pyromancer;
                    BeginTextBatch(fontBatch);
                }
                if (label.Pyromancer) { DrawVanillaFont(label); continue; }
                for (int i = 0; i < label.Digits.Length; i++)
                {
                    ParticleInfo p = label.Particles[i];
                    Texture2D texture = textures[label.Digits[i]].Value;
                    Main.spriteBatch.Draw(texture, new Vector2(p.Position.X, p.Position.Y) - Main.screenPosition,
                        null, p.Color, p.Rotation, new Vector2(texture.Width, texture.Height) * .5f,
                        new Vector2(p.Scale.X / texture.Width, p.Scale.Y / texture.Height), SpriteEffects.None, 0f);
                }
            }
            Main.spriteBatch.End();
        }
        private static void BeginTextBatch(bool vanillaFont)
        {
            Main.spriteBatch.Begin(SpriteSortMode.Deferred,
                vanillaFont ? BlendState.AlphaBlend : BlendState.NonPremultiplied,
                vanillaFont ? Main.DefaultSamplerState : SamplerState.PointClamp,
                DepthStencilState.None, RasterizerState.CullNone, null,
                vanillaFont ? Main.GameViewMatrix.ZoomMatrix : Main.GameViewMatrix.TransformationMatrix);
        }
        private static void DrawVanillaFont(Label label)
        {
            var font = FontAssets.CombatText[0].Value;
            var motion = label.Motion;
            Vector2 origin = label.TextSize * .5f;
            float targetScale = CombatText.TargetScale;
            float opacity = motion.scale / targetScale * motion.alpha;
            Color baseColor = CombatText.LifeRegenNegative;
            Color outline = new Color((int)(baseColor.R * opacity * .3f),
                (int)(baseColor.G * opacity * .3f), (int)(baseColor.B * opacity * .3f), (int)(baseColor.A * opacity));
            Color fill = new Color((int)(baseColor.R * opacity), (int)(baseColor.G * opacity),
                (int)(baseColor.B * opacity), (int)(baseColor.A * opacity));
            Vector2 position = motion.position - Main.screenPosition;
            if (Main.LocalPlayer.gravDir == -1f) position.Y = Main.screenHeight - position.Y;
            position += origin;
            // Same four tinted outline passes and central pass as Main's combat text draw.
            foreach (Vector2 offset in OutlineOffsets)
                Main.spriteBatch.DrawString(font, label.Text, position + offset * targetScale, outline,
                    motion.rotation, origin, motion.scale, SpriteEffects.None, 0f);
            Main.spriteBatch.DrawString(font, label.Text, position, fill,
                motion.rotation, origin, motion.scale, SpriteEffects.None, 0f);
        }
        private static readonly Vector2[] OutlineOffsets =
            { new(-1f, 0f), new(1f, 0f), new(0f, -1f), new(0f, 1f) };
    }
}