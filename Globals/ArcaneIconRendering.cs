using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace CAmod.Globals
{
    public sealed class ArcaneIconRendering : GlobalItem
    {
        public static float Multiplier => MathHelper.Clamp(
            ModContent.GetInstance<global::CAmod.Configs.UIConfig>().ArcaneAccessoryImageScale, 0.5f, 3f);

        private static bool IsArcaneName(string name) => name is "BloodMage" or "DimensionGate"
            or "LeafShield" or "Pyromancer" or "PhantomDragonLauncher";

        private static bool UsesArcaneRendering(Item item) => item.ModItem?.Mod.Name == "CAmod"
            && (item.ModItem.Name == "AncientEmblem" || (item.accessory && IsArcaneName(item.ModItem.Name)));

        public override void SetDefaults(Item item)
        {
            if (!UsesArcaneRendering(item)) return;
            // Match the standard 0.75 world presentation. Physical dimensions must
            // stay identical on clients/server regardless of local visual settings.
            item.width = 36;
            item.height = 50;
        }

        public static bool AppliesToTexture(string path) => path is "CAmod/Items/BloodMage"
            or "CAmod/Items/DimensionGate" or "CAmod/Items/LeafShield"
            or "CAmod/Items/Pyromancer"
            or "CAmod/Items/Borderless" or "CAmod/Items/Materials/AncientEmblem";

        public override bool PreDrawInWorld(Item item, SpriteBatch spriteBatch, Color lightColor,
            Color alphaColor, ref float rotation, ref float scale, int whoAmI)
        {
            if (!UsesArcaneRendering(item))
                return true;

            scale *= MathHelper.Clamp(ModContent.GetInstance<global::CAmod.Configs.UIConfig>().ArcaneAccessoryWorldScale, 0.25f, 2f);
            Texture2D texture = TextureAssets.Item[item.type].Value;
            Rectangle frame = Main.itemAnimations[item.type]?.GetFrame(texture) ?? texture.Bounds;
            // The 40x52 emblem uses the same 48x66 presentation bounds as the arcane accessories.
            Vector2 drawScale = new(scale);
            if (item.ModItem.Name == "AncientEmblem")
                drawScale *= new Vector2(48f / frame.Width, 66f / frame.Height);
            var state = new global::CAmod.Internal.ParticleLibrary.Core.SpriteBatchState(spriteBatch);
            if (state.BeginCalled) spriteBatch.End();
            try
            {
                spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp,
                    DepthStencilState.None, RasterizerState.CullCounterClockwise, null,
                    Main.GameViewMatrix.TransformationMatrix);
                spriteBatch.Draw(texture, item.Center - Main.screenPosition, frame, item.GetAlpha(lightColor),
                    rotation, frame.Size() * .5f, drawScale, SpriteEffects.None, 0f);
                spriteBatch.End();
            }
            finally
            {
                if (state.BeginCalled) global::CAmod.Internal.ParticleLibrary.Core.SpriteBatchState.Apply(spriteBatch, in state);
            }
            return false;
        }
        // Inventory item hooks run in the UI batch. Isolate filtering to this icon.
        public static void DrawInventoryLinear(SpriteBatch spriteBatch, Texture2D texture,
            Vector2 position, Rectangle frame, Color color, float rotation, Vector2 origin,
            float scale, SpriteEffects effects, float layerDepth)
        {
            spriteBatch.End();
            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp,
                DepthStencilState.None, RasterizerState.CullCounterClockwise, null, Main.UIScaleMatrix);
            try
            {
                spriteBatch.Draw(texture, position, frame, color, rotation, origin, scale, effects, layerDepth);
            }
            finally
            {
                spriteBatch.End();
                spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState,
                    DepthStencilState.None, RasterizerState.CullCounterClockwise, null, Main.UIScaleMatrix);
            }
        }
        public override bool PreDrawInInventory(Item item, SpriteBatch spriteBatch, Vector2 position,
            Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale)
        {
            if (!UsesArcaneRendering(item))
                return true;
            // Dimension Gate has its own renderer and per-item config multiplier.
            if (item.ModItem.Name == "DimensionGate") return true;
            DrawInventoryLinear(spriteBatch, TextureAssets.Item[item.type].Value, position, frame, drawColor, 0f,
                origin, scale * Multiplier, SpriteEffects.None, 0f);
            return false;
        }
    }
}
