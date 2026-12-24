using System;
using CAmod.Projectiles;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using global::CAmod.Internal.ParticleLibrary.Core.V3;
using global::CAmod.Internal.ParticleLibrary.Core.V3.Interfaces;
using global::CAmod.Internal.ParticleLibrary.Core.V3.Particles;
using global::CAmod.Internal.ParticleLibrary.Utilities;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace CAmod.Particles;

// Original additive Star: path particles behind beams, muzzle particles in front.
public sealed class YharonBeamStarSystem : ModSystem, IUpdatable
{
    private ParticleBuffer<YharonBeamStarBehavior> buffer;
    private ParticleBuffer<YharonBeamStarBehavior> muzzleBuffer;
    internal static bool Clearing;
    public override void OnModLoad()
    {
        if (Main.dedServ) return;
        ModContent.Request<Texture2D>("CAmod/Particles/Star", AssetRequestMode.ImmediateLoad);
        ModContent.Request<Texture2D>("CalamityMod/Particles/SmallBloom", AssetRequestMode.ImmediateLoad);
        buffer = new ParticleBuffer<YharonBeamStarBehavior>(8192);
        buffer.SetBlendState(BlendState.Additive).SetSamplerState(SamplerState.LinearClamp);
        muzzleBuffer = new ParticleBuffer<YharonBeamStarBehavior>(8192);
        muzzleBuffer.SetBlendState(BlendState.Additive).SetSamplerState(SamplerState.LinearClamp);
        ParticleManagerV3.RegisterUpdatable(this);
    }
    public void Update() { buffer?.Update(); muzzleBuffer?.Update(); }
    internal static void DrawBehindBeams() => ModContent.GetInstance<YharonBeamStarSystem>().buffer?.Render();
    internal static void DrawInFrontOfBeams() => ModContent.GetInstance<YharonBeamStarSystem>().muzzleBuffer?.Render();

    internal static void Emit(YharonFireBeamTest beam)
    {
        if (Main.dedServ) return;
        var s = beam.Settings;
        if (!s.YharonFireBeamStarsEnabled || beam.Age != 1f) return;
        var buffer = ModContent.GetInstance<YharonBeamStarSystem>().buffer;
        if (buffer == null) return;
        var p = beam.Projectile;
        float length = Math.Clamp(s.YharonFireBeamLength * p.scale, 0, 20000);
        float spacing = Math.Max(1f, s.YharonFireBeamStarSpacing);
        int count = Math.Clamp((int)(length / spacing), 0, 8192);
        float minimumSize = Math.Clamp(s.YharonFireBeamStarSizeMin, 0, 100);
        float maximumSize = Math.Clamp(s.YharonFireBeamStarSizeMax, minimumSize, 100);
        float minimumSpeed = Math.Clamp(s.YharonFireBeamStarSpeedMin, 0, 50);
        float maximumSpeed = Math.Clamp(s.YharonFireBeamStarSpeedMax, minimumSpeed, 50);
        Vector2 forward = p.rotation.ToRotationVector2();
        Vector2 normal = new(-forward.Y, forward.X);
        Color color = s.YharonFireBeamStarColor * Math.Clamp(s.YharonFireBeamStarOpacity, 0, 1);
        for (int i = 0; i < count; i++)
        {
            float distance = (i + Main.rand.NextFloat()) * length / Math.Max(count, 1);
            Vector2 position = p.Center + forward * distance + normal * Main.rand.NextFloat(-1, 1)
                * Math.Max(0, s.YharonFireBeamStarSpawnHalfWidth) * p.scale;
            Vector2 screen = position - Main.screenPosition;
            if (screen.X < -160 || screen.Y < -160 || screen.X > Main.screenWidth + 160 || screen.Y > Main.screenHeight + 160) continue;
            Vector2 velocity = Main.rand.NextVector2Unit() * Main.rand.NextFloat(minimumSpeed, maximumSpeed);
            float size = Main.rand.NextFloat(minimumSize, maximumSize);
            buffer.Create(new ParticleInfo(position.ToNumerics(), velocity.ToNumerics(), Main.rand.NextFloat(MathHelper.TwoPi),
                new System.Numerics.Vector2(size), color, Math.Clamp(s.YharonFireBeamStarLifetimeTicks, 1, 3600)));
        }
    }
    internal static void EmitMuzzle(YharonFireBeamTest beam)
    {
        if (Main.dedServ) return;
        var s = beam.Settings;
        if (!s.LazharMuzzleStarsEnabled || beam.Age != Math.Max(1, s.LazharMuzzleDelayTicks)) return;
        var buffer = ModContent.GetInstance<YharonBeamStarSystem>().muzzleBuffer;
        if (buffer == null) return;
        int spokes = Math.Clamp(s.LazharMuzzleSpokes, 1, 64);
        int steps = Math.Clamp(s.LazharMuzzleParticlesPerSpoke, 1, 64);
        // SolarElementalBeam's eight spokes, twelve radial velocity layers and white/yellow gradient.
        for (int i = 0; i < spokes; i++)
        {
            float angle = beam.Projectile.rotation + s.LazharMuzzleRotation + MathHelper.TwoPi * i / spokes;
            for (int j = 0; j < steps; j++)
            {
                float t = j / (float)steps;
                Vector2 velocity = angle.ToRotationVector2() * MathHelper.Lerp(s.LazharMuzzleSpeedInner, s.LazharMuzzleSpeedOuter, t);
                float size = Math.Max(0, MathHelper.Lerp(s.LazharMuzzleSizeInner, s.LazharMuzzleSizeOuter, t));
                Color color = Color.Lerp(s.LazharMuzzleColorInner, s.LazharMuzzleColorOuter, t) * Math.Clamp(s.LazharMuzzleOpacity, 0, 1);
                buffer.Create(new ParticleInfo(beam.Projectile.Center.ToNumerics(), velocity.ToNumerics(), angle,
                    new System.Numerics.Vector2(size), color, Math.Clamp(s.LazharMuzzleLifetimeTicks, 1, 3600)));
            }
        }
    }
    public override void OnWorldUnload()
    {
        Clearing = true;
        buffer?.Update(); buffer?.Update();
        muzzleBuffer?.Update(); muzzleBuffer?.Update();
        Clearing = false;
    }
    public override void Unload()
    {
        if (!Main.dedServ) ParticleManagerV3.UnregisterUpdatable(this);
        buffer = null;
        muzzleBuffer = null;
        Clearing = false;
        // ParticleManagerV3 owns and disposes registered geometry buffers.
    }
}

public sealed class YharonBeamStarBehavior : CosmicParticleBehavior
{
    public override void Update(ref ParticleInfo info)
    {
        if (YharonBeamStarSystem.Clearing) { info.Time = 0; info.Color = Color.Transparent; return; }
        base.Update(ref info);

    }
}
