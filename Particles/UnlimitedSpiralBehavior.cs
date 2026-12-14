using Microsoft.Xna.Framework;
using global::CAmod.Internal.ParticleLibrary.Core.V3.Particles;
using Terraria;

namespace CAmod.Particles
{
    // The spiral lives in the spawning player's local coordinate system.
    public sealed class UnlimitedSpiralBehavior : Behavior<ParticleInfo>
    {
        public override string Texture => "CalamityMod/ExtraTextures/BasicCircle";
        public override void Initialize(ref ParticleInfo info)
        {
            UnlimitedMaskSystem.ParticleCreated();
            Player owner = Main.player[System.Math.Clamp((int)info.Data[5], 0, Main.maxPlayers - 1)];
            var settings = owner.GetModPlayer<global::CAmod.Players.UnlimitedPlayer>();
            var local = info.Position - new System.Numerics.Vector2(owner.Center.X, owner.Center.Y);
            float angle = System.MathF.Atan2(info.Velocity.Y, info.Velocity.X);
            float radius = System.Math.Max(settings.SpiralRadiusMin, info.Velocity.Length() * settings.SpiralRadiusMultiplier);
            info.Data[0] = local.X - System.MathF.Cos(angle) * radius;
            info.Data[1] = local.Y - System.MathF.Sin(angle) * radius;
            info.Data[2] = angle; info.Data[3] = radius;
            info.Data[6] = local.X; info.Data[7] = local.Y;
            info.Color = Color.White;
        }
        private static void Expire(ref ParticleInfo info)
        {
            UnlimitedMaskSystem.ParticleExpired();
            info.Time = 0; info.Color = Color.Transparent;
        }
        public override void Update(ref ParticleInfo info)
        {
            Player owner = Main.player[System.Math.Clamp((int)info.Data[5], 0, Main.maxPlayers - 1)];
            if (UnlimitedMaskSystem.Clearing || !owner.active || owner.dead)
            { Expire(ref info); return; }
            var settings = owner.GetModPlayer<global::CAmod.Players.UnlimitedPlayer>();
            float progress = MathHelper.Clamp((info.Duration - info.Time + 1f) / info.Duration, 0f, 1f);
            float motion = 1f - progress;
            float turn = MathHelper.TwoPi * settings.SpiralTurns * (1f - System.MathF.Pow(motion, System.Math.Max(.01f, settings.SpiralEasePower)));
            info.Data[1] -= settings.SpiralRiseSpeed;
            float radius = info.Data[3] * System.MathF.Exp(MathHelper.Clamp(settings.SpiralRadialGrowth * turn, -20f, 20f));
            float angle = info.Data[2] + turn * settings.SpiralAngularMultiplier * info.Data[4];
            var next = new System.Numerics.Vector2(info.Data[0] + System.MathF.Cos(angle) * radius,
                info.Data[1] + System.MathF.Sin(angle) * radius);
            // Velocity excludes player translation so movement never changes stretch or rotation.
            info.Velocity = next - new System.Numerics.Vector2(info.Data[6], info.Data[7]);
            info.Data[6] = next.X; info.Data[7] = next.Y;
            info.Position = next + new System.Numerics.Vector2(owner.Center.X, owner.Center.Y);
            if (ParticleCulling.Cull(ref info)) { Expire(ref info); return; }
            float speed = info.Velocity.Length();
            if (speed > .001f) info.Rotation = System.MathF.Atan2(info.Velocity.Y, info.Velocity.X);
            float remaining = MathHelper.Clamp(info.Time / (float)info.Duration, 0f, 1f);
            float fade = MathHelper.Clamp((1f - remaining) / System.Math.Max(.001f, settings.SpiralFadeInFraction), 0f, 1f) * remaining;
            float shrink = MathHelper.Lerp(settings.SpiralEndScale, 1f, remaining);
            info.Scale = info.InitialScale * new System.Numerics.Vector2((1f + speed * settings.SpiralStretch) * shrink, shrink);
            info.Color = Color.White * fade;
            info.Time -= UnlimitedMaskSystem.LifetimeSteps;
            if (info.Time <= 0) UnlimitedMaskSystem.ParticleExpired();
        }
    }
}
