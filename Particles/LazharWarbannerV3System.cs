using System;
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

// Same SmallBloom visual and VelChangingSpark equations, batched through the local V3 library.
public sealed class LazharWarbannerV3System : ModSystem, IUpdatable
{
    private ParticleBuffer<LazharWarbannerV3Behavior> buffer;
    private Vector2 textureSize;
    internal static bool Clearing;
    internal static int LiveCount;
    internal static float LifetimeRate = 1f;
    public override void OnModLoad()
    {
        if (Main.dedServ) return;
        textureSize = ModContent.Request<Texture2D>("CalamityMod/Particles/SmallBloom", AssetRequestMode.ImmediateLoad).Value.Size();
        buffer = new ParticleBuffer<LazharWarbannerV3Behavior>(16384);
        buffer.SetBlendState(BlendState.Additive).SetSamplerState(SamplerState.LinearClamp);
        ParticleManagerV3.RegisterUpdatable(this);
    }
    public void Update()
    {
        // Snapshot once: all particles receive the same rate for this update.
        LifetimeRate = LiveCount >= 15000 ? 2f : LiveCount >= 10000 ? 1.5f : 1f;
        buffer?.Update();
    }
    internal static void Draw() => ModContent.GetInstance<LazharWarbannerV3System>().buffer?.Render();
    internal static void Emit(Vector2 position, Vector2 velocity, Vector2 endVelocity, int lifetime,
        float scale, Color color, Vector2 stretch, float shrinkSpeed, float lerpRate)
    {
        if (Main.dedServ) return;
        var system = ModContent.GetInstance<LazharWarbannerV3System>();
        if (system.buffer == null) return;
        Vector2 pixelSize = system.textureSize * stretch * scale;
        system.buffer.Create(new ParticleInfo(position.ToNumerics(), velocity.ToNumerics(), 0,
            pixelSize.ToNumerics(), color, lifetime, endVelocity.X, endVelocity.Y, shrinkSpeed, lerpRate, 0f));
    }
    public override void OnWorldUnload()
    {
        Clearing = true;
        buffer?.Update(); buffer?.Update();
        LiveCount = 0;
        LifetimeRate = 1f;
        Clearing = false;
    }
    public override void Unload()
    {
        if (!Main.dedServ) ParticleManagerV3.UnregisterUpdatable(this);
        buffer = null;
        Clearing = false;
        // Geometry buffers belong to ParticleManagerV3 and are disposed by it.
        LiveCount = 0;
        LifetimeRate = 1f;
    }
}

public sealed class LazharWarbannerV3Behavior : Behavior<ParticleInfo>
{
    public override string Texture => "CalamityMod/Particles/SmallBloom";
    public override void Initialize(ref ParticleInfo info) => LazharWarbannerV3System.LiveCount++;
    public override void Update(ref ParticleInfo info)
    {
        if (LazharWarbannerV3System.Clearing) { info.Time = 0; info.Color = Color.Transparent; return; }
        // Calamity moves first and increments age before calling VelChangingSpark.Update.
        info.Position += info.Velocity;
        // Keep fractional age so 1.5x does not round up to 2x or discard half ticks.
        info.Data[4] += LazharWarbannerV3System.LifetimeRate;
        float progress = MathHelper.Clamp(info.Data[4] / info.Duration, 0, 1);
        if (progress < .5f) info.Scale *= .95f;
        info.Color = Color.Lerp(info.InitialColor, Color.Transparent, progress * progress * progress);
        if (progress < .8f)
        {
            info.Velocity *= .95f;
            info.Data[0] *= .95f;
            info.Data[1] *= .95f;
        }
        var endVelocity = new System.Numerics.Vector2(info.Data[0], info.Data[1]);
        info.Velocity = System.Numerics.Vector2.Lerp(info.Velocity, endVelocity, info.Data[3]);
        info.Rotation = MathF.Atan2(info.Velocity.Y, info.Velocity.X) + MathHelper.PiOver2;
        info.Scale *= new System.Numerics.Vector2(1 - .2f * info.Data[2], 1 + .2f * info.Data[2]);
        info.Time = Math.Max(0, (int)MathF.Ceiling(info.Duration - info.Data[4]));
        if (info.Time <= 0)
            LazharWarbannerV3System.LiveCount = Math.Max(0, LazharWarbannerV3System.LiveCount - 1);
    }
}
