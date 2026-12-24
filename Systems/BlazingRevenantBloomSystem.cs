using CAmod.Internal.ParticleLibrary.Core;
using CAmod.Projectiles;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace CAmod.Systems;

// Isolated bright-pass bloom, not a scene filter: no other projectiles or world pixels enter it.
public sealed class BlazingRevenantBloomSystem : ModSystem
{
    private Asset<Effect> shader;
    private RenderTarget2D source, ping, glow;
    private bool ready;
    private Vector2 capturedScreenPosition;

    public override void Load()
    {
        if (Main.dedServ) return;
        shader = ModContent.Request<Effect>("CAmod/Effects/BlazingRevenantBloom");
        Main.OnPreDraw += Prepare;
        On_Main.DrawProjectiles += DrawProjectiles;
    }

    private void Prepare(GameTime time)
    {
        ready = false;
        if (Main.gameMenu || Main.screenWidth <= 0 || Main.screenHeight <= 0) return;
        int type = ModContent.ProjectileType<fire>();
        bool active = BlazingRevenantTrailSystem.Active;
        foreach (Projectile p in Main.ActiveProjectiles)
            if (p.type == type) { active = true; break; }
        if (!active) return;

        GraphicsDevice device = Main.graphics.GraphicsDevice;
        if (device.IsDisposed) return;
        int width = (Main.screenWidth + 1) / 2;
        int height = (Main.screenHeight + 1) / 2;
        var targets = device.GetRenderTargets();
        var viewport = device.Viewport;
        var state = new SpriteBatchState(Main.spriteBatch);
        if (state.BeginCalled) Main.spriteBatch.End();
        try
        {
            EnsureTargets(device, width, height);
            device.SetRenderTarget(source);
            device.Clear(Color.Transparent);
            Matrix transform = Main.GameViewMatrix.TransformationMatrix
                * Matrix.CreateScale(width / (float)Main.screenWidth, height / (float)Main.screenHeight, 1f);
            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, null, transform);
            foreach (Projectile p in Main.ActiveProjectiles)
            {
                if (p.type != type || p.ModProjectile is not fire flame) continue;
                Vector2 screen = p.Center - Main.screenPosition;
                if (screen.X < -250 || screen.Y < -250 || screen.X > Main.screenWidth + 250 || screen.Y > Main.screenHeight + 250) continue;
                flame.DrawVisuals();
            }
            BlazingRevenantTrailSystem.Draw();
            Main.spriteBatch.End();
            Process(device, source, ping, "Extract", Vector2.Zero);
            Process(device, ping, glow, "Blur", new Vector2(2f / width, 0));
            Process(device, glow, ping, "Blur", new Vector2(0, 2f / height));
            // A second wider pair gives the bright core a soft halo instead of a duplicate sprite.
            Process(device, ping, glow, "Blur", new Vector2(3f / width, 0));
            Process(device, glow, ping, "Blur", new Vector2(0, 3f / height));
            capturedScreenPosition = Main.screenPosition;
            ready = true;
        }
        finally
        {
            if (new SpriteBatchState(Main.spriteBatch).BeginCalled) Main.spriteBatch.End();
            device.SetRenderTargets(targets);
            device.Viewport = viewport;
            if (state.BeginCalled) SpriteBatchState.Apply(Main.spriteBatch, in state);
        }
    }

    private void Process(GraphicsDevice device, Texture2D input, RenderTarget2D output, string pass, Vector2 step)
    {
        device.SetRenderTarget(output);
        device.Clear(Color.Transparent);
        Effect effect = shader.Value;
        effect.Parameters["BlurStep"].SetValue(step);
        // Apply one selected pass explicitly; avoid SpriteBatch replaying every technique pass.
        Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.Opaque, SamplerState.LinearClamp,
            DepthStencilState.None, RasterizerState.CullNone);
        effect.CurrentTechnique.Passes[pass].Apply();
        Main.spriteBatch.Draw(input, new Rectangle(0, 0, output.Width, output.Height), Color.White);
        Main.spriteBatch.End();
    }

    private void DrawProjectiles(On_Main.orig_DrawProjectiles orig, Main self)
    {
        orig(self);
        if (Main.gameMenu || (!BlazingRevenantTrailSystem.Active && !ready)) return;
        var state = new SpriteBatchState(Main.spriteBatch);
        if (state.BeginCalled) Main.spriteBatch.End();
        try
        {
            if (BlazingRevenantTrailSystem.Active)
            {
                Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                    Main.DefaultSamplerState, DepthStencilState.None, RasterizerState.CullNone, null,
                    Main.GameViewMatrix.TransformationMatrix);
                BlazingRevenantTrailSystem.Draw();
                Main.spriteBatch.End();
            }
            if (!ready || ping == null || ping.IsDisposed) return;
            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone);
            // Zero output alpha under premultiplied blending adds RGB without darkening the scene.
            Vector2 shift = Vector2.TransformNormal(capturedScreenPosition - Main.screenPosition,
                Main.GameViewMatrix.TransformationMatrix);
            Main.spriteBatch.Draw(ping, shift, null, new Color(.8f, .8f, .8f, 0f), 0f, Vector2.Zero,
                new Vector2(Main.screenWidth / (float)ping.Width, Main.screenHeight / (float)ping.Height), SpriteEffects.None, 0f);
            Main.spriteBatch.End();
        }
        finally { if (state.BeginCalled) SpriteBatchState.Apply(Main.spriteBatch, in state); }
    }

    private void EnsureTargets(GraphicsDevice device, int width, int height)
    {
        if (source != null && !source.IsDisposed && !source.IsContentLost && source.Width == width && source.Height == height
            && ping != null && !ping.IsDisposed && !ping.IsContentLost && glow != null && !glow.IsDisposed && !glow.IsContentLost) return;
        DisposeTargets();
        source = new RenderTarget2D(device, width, height, false, SurfaceFormat.Color, DepthFormat.None);
        ping = new RenderTarget2D(device, width, height, false, SurfaceFormat.Color, DepthFormat.None);
        glow = new RenderTarget2D(device, width, height, false, SurfaceFormat.Color, DepthFormat.None);
    }

    private void DisposeTargets()
    {
        source?.Dispose(); ping?.Dispose(); glow?.Dispose();
        source = ping = glow = null;
    }

    public override void OnWorldUnload() => ready = false;
    public override void Unload()
    {
        if (Main.dedServ) return;
        Main.OnPreDraw -= Prepare;
        On_Main.DrawProjectiles -= DrawProjectiles;
        ready = false;
        shader = null;
        Main.QueueMainThreadAction(DisposeTargets);
    }
}
