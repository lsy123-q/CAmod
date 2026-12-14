using System;
using Microsoft.Xna.Framework;
using global::CAmod.Internal.ParticleLibrary.Core.V3.Particles;

namespace CAmod.Particles
{
    public class FlameWardSpiralBehavior : Behavior<ParticleInfo>
    {
        public override string Texture => "CAmod/Particles/Star";
        private const float TotalTurn = MathHelper.TwoPi * 2f;
        private const float AngularSpeedMultiplier = 0.6f;
        private const float SpiralGrowth = 0.18f;

        public override void Initialize(ref ParticleInfo info)
        {
            // Store the fixed spiral origin and its randomized initial direction/radius per particle.
            float angle = MathF.Atan2(info.Velocity.Y, info.Velocity.X);
            float radius = Math.Max(1f, info.Velocity.Length() * 2f);
            info.Data[0] = info.Position.X - MathF.Cos(angle) * radius;
            info.Data[1] = info.Position.Y - MathF.Sin(angle) * radius;
            info.Data[2] = angle;
            info.Data[3] = radius;
            // Data[4] is the turn direction captured at spawn: right = +1, left = -1.
        }

        public override void Update(ref ParticleInfo info)
        {
            if (ParticleCulling.Cull(ref info)) return;

            // Keep radial growth independent of the clockwise angular speed multiplier.
            // Cubic ease-out concentrates rotation at birth and reduces angular speed to zero at death.
            float lifeProgress = MathHelper.Clamp((info.Duration - info.Time + 1f) / info.Duration, 0f, 1f);
            float remainingMotion = 1f - lifeProgress;
            float turn = TotalTurn * (1f - remainingMotion * remainingMotion * remainingMotion);
            // Drift the spiral origin upward by 2 pixels per tick.
            info.Data[1] -= 2f;
            float radius = info.Data[3] * MathF.Exp(SpiralGrowth * turn);
            float angle = info.Data[2] + turn * AngularSpeedMultiplier * info.Data[4];
            var nextPosition = new System.Numerics.Vector2(
                info.Data[0] + MathF.Cos(angle) * radius,
                info.Data[1] + MathF.Sin(angle) * radius);
            info.Velocity = nextPosition - info.Position;
            info.Position = nextPosition;
            float speed = info.Velocity.Length();
            if (speed > 0.001f)
                info.Rotation = MathF.Atan2(info.Velocity.Y, info.Velocity.X);

            float remaining = MathHelper.Clamp(info.Time / (float)info.Duration, 0f, 1f);
            float age = 1f - remaining;
            float fade = MathHelper.Clamp(age / 0.1f, 0f, 1f) * remaining;
            float stretch = 1f + speed * 0.25f;
            float shrink = 0.5f + 0.5f * remaining;
            info.Scale = new System.Numerics.Vector2(
                info.InitialScale.X * stretch * shrink,
                info.InitialScale.Y * shrink);
            // Additive blending applies alpha to RGB, so fade alpha without dimming RGB twice.
            info.Color = new Color(info.InitialColor.R, info.InitialColor.G, info.InitialColor.B,
                (byte)(info.InitialColor.A * fade));
            info.Time--;
        }
    }
}
