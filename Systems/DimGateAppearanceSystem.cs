using System.Collections.Generic;
using CAmod.Internal.ParticleLibrary.Core;
using CAmod.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace CAmod.Systems;

public sealed class DimGateAppearanceSystem : ModSystem
{
    private const int Size = 512;
    private Asset<Effect> effect;
    private readonly Dictionary<int, RenderTarget2D> images = new();
    private readonly Dictionary<int, RenderTarget2D> silhouettes = new();
    private RenderTarget2D layer;
    private Vector2 captureOffset;
    private bool preparing;
    private static RenderTarget2D Target(GraphicsDevice device) => new RenderTarget2D(device, Size, Size, false,
        SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);

    public override void Load()
    {
        if (Main.dedServ) return;
        effect = ModContent.Request<Effect>("CAmod/Effects/DimGateSilhouette", AssetRequestMode.ImmediateLoad);
        Main.OnPreDraw += Prepare;
        On_PlayerDrawLayers.DrawPlayer_RenderAllLayers += Render;
    }

    private void Prepare(GameTime time)
    {
        if (Main.gameMenu) return;
        var device = Main.graphics.GraphicsDevice;
        var targets = device.GetRenderTargets();
        var viewport = device.Viewport;
        var state = new SpriteBatchState(Main.spriteBatch);
        if (state.BeginCalled) Main.spriteBatch.End();
        preparing = true;
        try
        {
            foreach (Player player in Main.ActivePlayers)
            {
                if (player.dead || player.GetModPlayer<DimGatePlayer>().SilhouetteStrength <= 0) continue;
                if (!images.TryGetValue(player.whoAmI, out var target) || target.IsDisposed || target.IsContentLost)
                {
                    target?.Dispose();
                    images[player.whoAmI] = target = Target(device);
                }
                if (!silhouettes.TryGetValue(player.whoAmI, out var silhouette) || silhouette.IsDisposed || silhouette.IsContentLost)
                {
                    silhouette?.Dispose();
                    silhouettes[player.whoAmI] = silhouette = Target(device);
                }
                if (layer == null || layer.IsDisposed || layer.IsContentLost) { layer?.Dispose(); layer = Target(device); }
                device.SetRenderTarget(silhouette);
                device.Clear(Color.Transparent);
                device.SetRenderTarget(target);
                device.Clear(Color.Transparent);
                Vector2 offset = new Vector2(Size / 2f) - (player.Center - Main.screenPosition);
                captureOffset = offset;
                Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.PointClamp,
                    DepthStencilState.None, RasterizerState.CullNone, null, Matrix.CreateTranslation(offset.X, offset.Y, 0));
                Main.PlayerRenderer.DrawPlayer(Main.Camera, player, player.position + new Vector2(0, player.gfxOffY),
                    player.fullRotation, player.fullRotationOrigin);
                Main.spriteBatch.End();
            }
        }
        finally
        {
            preparing = false;
            if (new SpriteBatchState(Main.spriteBatch).BeginCalled) Main.spriteBatch.End();
            device.SetRenderTargets(targets);
            device.Viewport = viewport;
            if (state.BeginCalled) SpriteBatchState.Apply(Main.spriteBatch, in state);
        }
    }

    private void Render(On_PlayerDrawLayers.orig_DrawPlayer_RenderAllLayers orig, ref PlayerDrawSet info)
    {
        if (preparing)
        {
            // First preserve the fully dyed, normally composited image for the transition.
            PlayerDrawLayers.DrawPlayer_RenderAllLayersSlow(ref info);
            Main.spriteBatch.End();
            var device = Main.graphics.GraphicsDevice;
            var data = info.DrawDataCache;
            int heldIndex = info.projectileDrawPosition;
            var singleton = new List<DrawData>(1);
            try
            {
                info.DrawDataCache = singleton;
                info.projectileDrawPosition = -1;
                SetParameters(info.drawPlayer.GetModPlayer<DimGatePlayer>());
                foreach (DrawData entry in data)
                {
                    if (entry.texture == null) continue;
                    device.SetRenderTarget(layer);
                    device.Clear(Color.Transparent);
                    Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.PointClamp,
                        DepthStencilState.None, RasterizerState.CullNone, null,
                        Matrix.CreateTranslation(captureOffset.X, captureOffset.Y, 0));
                    singleton.Clear();
                    singleton.Add(entry);
                    PlayerDrawLayers.DrawPlayer_RenderAllLayersSlow(ref info);
                    Main.spriteBatch.End();
                    device.SetRenderTarget(silhouettes[info.drawPlayer.whoAmI]);
                    effect.Value.CurrentTechnique = effect.Value.Techniques["Layer"];
                    Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.PointClamp,
                        DepthStencilState.None, RasterizerState.CullNone, effect.Value);
                    Main.spriteBatch.Draw(layer, Vector2.Zero, Color.White);
                    Main.spriteBatch.End();
                }
            }
            finally
            {
                info.DrawDataCache = data;
                info.projectileDrawPosition = heldIndex;
                device.SetRenderTarget(images[info.drawPlayer.whoAmI]);
                Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.PointClamp,
                    DepthStencilState.None, RasterizerState.CullNone, null,
                    Matrix.CreateTranslation(captureOffset.X, captureOffset.Y, 0));
            }
            return;
        }
        var settings = info.drawPlayer.GetModPlayer<DimGatePlayer>();
        float strength = settings.SilhouetteStrength;
        if (strength <= 0 || !images.TryGetValue(info.drawPlayer.whoAmI, out var target) || target.IsDisposed)
        {
            orig(ref info);
            return;
        }
        var state = new SpriteBatchState(Main.spriteBatch);
        if (state.BeginCalled) Main.spriteBatch.End();
        try
        {
            Effect shader = effect.Value;
            SetParameters(settings);
            shader.CurrentTechnique = shader.Techniques["DimGate"];
            shader.Parameters["SilhouetteImage"].SetValue(silhouettes[info.drawPlayer.whoAmI]);
            Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.PointClamp,
                DepthStencilState.None, RasterizerState.CullNone, shader, Main.GameViewMatrix.TransformationMatrix);
            Vector2 position = info.Position + new Vector2(info.drawPlayer.width / 2f, info.drawPlayer.height / 2f) - Main.screenPosition;
            Main.spriteBatch.Draw(target, position, null, Color.White * (1f - info.shadow), 0,
                new Vector2(Size / 2f), 1f, SpriteEffects.None, 0);
            Main.spriteBatch.End();
        }
        finally
        {
            if (new SpriteBatchState(Main.spriteBatch).BeginCalled) Main.spriteBatch.End();
            if (state.BeginCalled) SpriteBatchState.Apply(Main.spriteBatch, in state);
        }
    }

    private void SetParameters(DimGatePlayer settings)
    {
        Effect shader = effect.Value;
        float strength = settings.SilhouetteStrength;
        shader.Parameters["uColor"].SetValue(settings.DimGateSilhouetteColor.ToVector3());
        shader.Parameters["uStrength"].SetValue(strength);
        shader.Parameters["uTexel"].SetValue(new Vector2(1f / Size));
        shader.Parameters["uThickness"].SetValue(MathHelper.Clamp(settings.DimGateOutlineThickness, 0, 16));
        shader.Parameters["uOpacity"].SetValue(MathHelper.Clamp(settings.DimGateSilhouetteOpacity, 0, 1));
        shader.Parameters["uInterior"].SetValue(MathHelper.Clamp(settings.DimGateInteriorBrightness, 0, 1));
        shader.Parameters["uMinCoverage"].SetValue(MathHelper.Clamp(settings.DimGateMinimumCoverage, 0, 1));
        shader.Parameters["uMinBrightness"].SetValue(MathHelper.Clamp(settings.DimGateMinimumBrightness, 0, 1));
    }

    public override void Unload()
    {
        Main.OnPreDraw -= Prepare;
        Main.QueueMainThreadAction(() => { foreach (var target in images.Values) target.Dispose(); images.Clear();
            foreach (var target in silhouettes.Values) target.Dispose(); silhouettes.Clear(); layer?.Dispose(); });
    }
}
