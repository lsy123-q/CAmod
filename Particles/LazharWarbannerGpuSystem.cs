using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using CAmod.Graphics.Particles;
using global::CAmod.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace CAmod.Particles;

// Same SmallBloom visual and VelChangingSpark equations, batched through the local GPU library.
public sealed class LazharWarbannerGpuSystem : ModSystem, IGpuUpdatable
{
    private GpuParticleBuffer<LazharWarbannerProfile> buffer;
    private Vector2 textureSize;
    internal static bool Clearing;
    internal static int LiveCount;
    internal static float LifetimeRate = 1f;
    public override void OnModLoad()
    {
        if (Main.dedServ) return;
        textureSize = ModContent.Request<Texture2D>("CalamityMod/Particles/SmallBloom", AssetRequestMode.ImmediateLoad).Value.Size();
        buffer = new GpuParticleBuffer<LazharWarbannerProfile>(16384);
        buffer.SetBlendState(BlendState.Additive).SetSamplerState(SamplerState.LinearClamp);
        GpuParticleManager.RegisterUpdatable(this);
    }
    public void Update()
    {
        // Snapshot once: all particles receive the same rate for this update.
        LifetimeRate = LiveCount >= 15000 ? 2f : LiveCount >= 10000 ? 1.5f : 1f;
        buffer?.Update();
    }
    internal static void Draw() => ModContent.GetInstance<LazharWarbannerGpuSystem>().buffer?.Render();
    internal static void Emit(Vector2 position, Vector2 velocity, Vector2 endVelocity, int lifetime,
        float scale, Color color, Vector2 stretch, float shrinkSpeed, float lerpRate)
    {
        if (Main.dedServ) return;
        var system = ModContent.GetInstance<LazharWarbannerGpuSystem>();
        if (system.buffer == null) return;
        Vector2 pixelSize = system.textureSize * stretch * scale;
        system.buffer.Create(new GpuParticleSpawn(position.ToNumerics(), velocity.ToNumerics(), 0,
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
        if (!Main.dedServ) GpuParticleManager.UnregisterUpdatable(this);
        buffer = null;
        Clearing = false;
        // Geometry buffers belong to GpuParticleManager and are disposed by it.
        LiveCount = 0;
        LifetimeRate = 1f;
    }
}

