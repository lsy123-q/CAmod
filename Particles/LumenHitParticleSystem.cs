using System;
using System.Collections.Generic;
using CAmod.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using global::CAmod.Internal.ParticleLibrary.Core;
using global::CAmod.Internal.ParticleLibrary.Core.V3;
using global::CAmod.Internal.ParticleLibrary.Core.V3.Interfaces;
using global::CAmod.Internal.ParticleLibrary.Core.V3.Particles;
using global::CAmod.Internal.ParticleLibrary.Utilities;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.Graphics.Shaders;
using Terraria.ModLoader;

namespace CAmod.Particles
{
    public sealed class LumenHitParticleSystem : ModSystem, IUpdatable, IRenderable
    {
        private static readonly Dictionary<int, LumenHitBuffer> buffers = new();
        private static readonly Dictionary<int, DyeSurfaces> surfaces = new();
        private static Asset<Texture2D> star;
        private static Asset<Effect> inputEffect, correctionEffect;
        internal static bool Clearing;
        public override void OnModLoad()
        {
            if (Main.dedServ) return;
            star = ModContent.Request<Texture2D>("CAmod/Particles/Star");
            inputEffect = ModContent.Request<Effect>("CAmod/Effects/LumenDyeInput");
            correctionEffect = ModContent.Request<Effect>("CAmod/Effects/LumenDyeBrightness");
            ParticleManagerV3.RegisterUpdatable(this);
            ParticleManagerV3.RegisterRenderable(Layer.BeforeDust, this);
            Main.OnPreDraw += PrepareTextures;
        }
        public static void Emit(Player player, int count)
        {
            if (Main.dedServ || star == null || count <= 0) return;
            var settings = player.GetModPlayer<LumenAegisPlayer>();
            int lifetime = Math.Clamp(settings.ttParticleLifetime, 1, 3600);
            float minSpeed = float.IsFinite(settings.ttParticleSpeedMin) ? Math.Clamp(settings.ttParticleSpeedMin, 0f, 100f) : 1.5f;
            float maxSpeed = float.IsFinite(settings.ttParticleSpeedMax) ? Math.Clamp(settings.ttParticleSpeedMax, minSpeed, 100f) : Math.Max(minSpeed, 4.5f);
            int owner = player.whoAmI;
            if (!buffers.TryGetValue(owner, out var buffer)) buffers[owner] = buffer = new LumenHitBuffer(owner);
            for (int i = 0; i < Math.Clamp(count, 0, 2000); i++)
            {
                Vector2 direction = Main.rand.NextVector2Unit();
                Vector2 position = player.Center + direction * 20f;
                Vector2 velocity = direction * Main.rand.NextFloat(minSpeed, maxSpeed);
                // Exact DimGatePlayer start-particle size formula, progress 1..20:20.2..24px.
                float size = ((Main.rand.Next(1, 21) + 100f) / 100f) * 2f * 10f;
                buffer.Create(new ParticleInfo(position.ToNumerics(), velocity.ToNumerics(),
                    Main.rand.NextFloat(MathHelper.TwoPi), new System.Numerics.Vector2(size), Color.White,
                    lifetime, owner));
            }
        }
        internal static void Created(int owner) { if (buffers.TryGetValue(owner, out var b)) b.Live++; }
        public static void EmitRecovery(Player player, int count)
        {
            if (Main.dedServ || star == null || count <= 0) return;
            int owner = player.whoAmI;
            if (!buffers.TryGetValue(owner, out var buffer)) buffers[owner] = buffer = new LumenHitBuffer(owner);
            for (int i = 0; i < Math.Min(40, count); i++)
            {
                Vector2 offset = Main.rand.NextVector2Square(-40f, 40f);
                buffer.Create(new ParticleInfo((player.Center + offset).ToNumerics(),
                    (-offset * .075f).ToNumerics(), Main.rand.NextFloat(MathHelper.TwoPi),
                    new System.Numerics.Vector2(12f), Color.White, 20, owner, 1f));
            }
        }
        internal static void Expired(int owner) { if (buffers.TryGetValue(owner, out var b)) b.Live = Math.Max(0, b.Live - 1); }
        internal static Texture2D TextureFor(int owner)
        {
            if (!surfaces.TryGetValue(owner, out var s) || !s.Ready) return null;
            return Main.player[owner].GetModPlayer<LumenAegisPlayer>().LumenDyeShader == 0 ? s.Original : s.Final;
        }
        public void Update() { foreach (var buffer in buffers.Values) buffer.Update(); }
        public void Render()
        {
            if (Main.dedServ) return;
            var state = new SpriteBatchState(Main.spriteBatch);
            if (state.BeginCalled) Main.spriteBatch.End();
            try { foreach (var buffer in buffers.Values) if (buffer.Live > 0) buffer.Render(); }
            finally { if (state.BeginCalled) SpriteBatchState.Apply(Main.spriteBatch, in state); }
        }
        public override void OnWorldUnload()
        {
            Clearing = true;
            foreach (var buffer in buffers.Values) { buffer.Update(); buffer.Update(); buffer.Live = 0; }
            Clearing = false;
            ClearSurfaces();
        }
        private static void ClearSurfaces()
        {
            var old = new List<DyeSurfaces>(surfaces.Values); surfaces.Clear();
            if (old.Count > 0) Main.QueueMainThreadAction(() => { foreach (var s in old) s.Dispose(); });
        }
        public override void Unload()
        {
            if (!Main.dedServ) { Main.OnPreDraw -= PrepareTextures; ParticleManagerV3.UnregisterUpdatable(this); }
            ClearSurfaces(); buffers.Clear(); star = null; inputEffect = correctionEffect = null; Clearing = false;
            // Geometry buffers are disposed by ParticleLibrary's manager on unload.
        }

        private sealed class DyeSurfaces : IDisposable
        {
            public readonly RenderTarget2D Original, Input, Dyed, Final;
            public bool Ready;
            public DyeSurfaces(GraphicsDevice device, int w, int h)
            {
                Original = new(device, w, h, false, SurfaceFormat.Color, DepthFormat.None);
                Input = new(device, w, h, false, SurfaceFormat.Color, DepthFormat.None);
                Dyed = new(device, w, h, false, SurfaceFormat.HalfVector4, DepthFormat.None);
                Final = new(device, w, h, false, SurfaceFormat.HalfVector4, DepthFormat.None);
            }
            public void Dispose() { Original.Dispose(); Input.Dispose(); Dyed.Dispose(); Final.Dispose(); }
        }
        private static void PrepareTextures(GameTime time)
        {
            if (Main.dedServ || Main.gameMenu || star == null) return;
            Texture2D texture = star.Value;
            var device = Main.graphics.GraphicsDevice;
            var bindings = device.GetRenderTargets(); var viewport = device.Viewport;
            var state = new SpriteBatchState(Main.spriteBatch);
            var old0 = device.Textures[0]; var old1 = device.Textures[1]; var old2 = device.Textures[2];
            var sampler1 = device.SamplerStates[1]; var sampler2 = device.SamplerStates[2];
            bool suspended = false, begun = false;
            void Begin(RenderTarget2D target)
            {
                device.Textures[0] = null; device.Textures[1] = null; device.Textures[2] = null;
                device.SetRenderTarget(target); device.Clear(Color.Transparent);
                Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.Opaque, SamplerState.LinearClamp,
                    DepthStencilState.None, RasterizerState.CullNone); begun = true;
            }
            void End() { Main.spriteBatch.End(); begun = false; }
            try
            {
                foreach (var pair in buffers)
                {
                    if (pair.Value.Live <= 0) continue;
                    int owner = pair.Key; Player player = Main.player[owner];
                    if (!suspended) { if (state.BeginCalled) Main.spriteBatch.End(); suspended = true; }
                    if (!surfaces.TryGetValue(owner, out var s))
                    {
                        surfaces[owner] = s = new DyeSurfaces(device, texture.Width, texture.Height);
                        // Bake the original blue Star once, including its original texture alpha.
                        Begin(s.Original);
                        Main.spriteBatch.Draw(texture, Vector2.Zero, new Color(80, 160, 255)); End();
                        Begin(s.Input); inputEffect.Value.CurrentTechnique.Passes[0].Apply();
                        Main.spriteBatch.Draw(s.Original, Vector2.Zero, Color.White); End();
                    }
                    int dye = player.GetModPlayer<LumenAegisPlayer>().LumenDyeShader;
                    if (dye != 0)
                    {
                        Begin(s.Dyed);
                        var data = new DrawData(s.Input, Vector2.Zero, null, Color.White, 0f, Vector2.Zero, 1f, SpriteEffects.None, 0);
                        GameShaders.Armor.GetSecondaryShader(dye, player).Apply(player, data);
                        data.Draw(Main.spriteBatch); End();
                        Begin(s.Final);
                        device.Textures[1] = s.Original; device.SamplerStates[1] = SamplerState.LinearClamp;
                        correctionEffect.Value.CurrentTechnique.Passes[0].Apply();
                        Main.spriteBatch.Draw(s.Dyed, Vector2.Zero, Color.White); End();
                    }
                    s.Ready = true;
                }
            }
            finally
            {
                if (begun) Main.spriteBatch.End();
                if (suspended)
                {
                    device.SetRenderTargets(bindings); device.Viewport = viewport;
                    device.Textures[0] = old0; device.Textures[1] = old1; device.Textures[2] = old2;
                    device.SamplerStates[1] = sampler1; device.SamplerStates[2] = sampler2;
                    if (state.BeginCalled) SpriteBatchState.Apply(Main.spriteBatch, in state);
                }
            }
        }
    }
    public sealed class LumenHitStarBehavior : CosmicParticleBehavior
    {
        public override void Initialize(ref ParticleInfo info) => LumenHitParticleSystem.Created((int)info.Data[0]);
        public override void Update(ref ParticleInfo info)
        {
            if (LumenHitParticleSystem.Clearing) { info.Time = 0; info.Color = Color.Transparent; }
            else if (info.Data.Length > 1 && info.Data[1] == 1f)
            {
                var p = Main.player[(int)info.Data[0]];
                var target = p.Center.ToNumerics();
                info.Position = System.Numerics.Vector2.Lerp(info.Position, target, .16f);
                float fade = info.Time / (float)info.Duration;
                info.Color = info.InitialColor * fade;
                info.Scale = info.InitialScale * fade;
                info.Time--;
            }
            else base.Update(ref info);
            if (info.Time <= 0) LumenHitParticleSystem.Expired((int)info.Data[0]);
        }
    }
    public sealed class LumenHitBuffer : ParticleBuffer<LumenHitStarBehavior>
    {
        private readonly int owner;
        public int Live;
        public LumenHitBuffer(int owner) : base(4096)
        { this.owner = owner; SetBlendState(Microsoft.Xna.Framework.Graphics.BlendState.Additive); SetSamplerState(Microsoft.Xna.Framework.Graphics.SamplerState.LinearClamp); }
        public override void Render()
        {
            Texture2D texture = LumenHitParticleSystem.TextureFor(owner);
            if (!PrepareForRender() || Live <= 0 || texture == null) return;
            GetBuffers(out var vertices, out var indices);
            var device = Main.graphics.GraphicsDevice;
            device.RasterizerState = Main.LocalPlayer.gravDir == -1f ? RasterizerState.CullClockwise : RasterizerState.CullCounterClockwise;
            device.BlendState = BlendState; device.SamplerStates[0] = SamplerState;
            device.SetVertexBuffers(vertices); device.Indices = indices; device.Textures[0] = texture;
            ParticleManagerV3.InstancedParticleEffect.Apply();
            device.DrawInstancedPrimitives(PrimitiveType.TriangleList, 0, 0, 4, 0, 2, GetMaxInstances());
        }
    }
}
