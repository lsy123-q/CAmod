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
            or "GlassCannon" or "LeafShield" or "Pyromancer" or "PhantomDragonLauncher";

        public static bool AppliesToTexture(string path) => path is "CAmod/Items/BloodMage"
            or "CAmod/Items/DimensionGate" or "CAmod/Items/GlassCannon" or "CAmod/Items/LeafShield"
            or "CAmod/Items/Pyromancer" or "CAmod/Items/PhantomDragonLauncher"
            or "CAmod/Items/Borderless" or "asd/Items/GlassCannon" or "asd/Items/PhantomDragonLauncher";

        public override bool PreDrawInWorld(Item item, SpriteBatch spriteBatch, Color lightColor,
            Color alphaColor, ref float rotation, ref float scale, int whoAmI)
        {
            if (item.ModItem?.Mod.Name is not ("CAmod" or "asd") || !item.accessory || !IsArcaneName(item.ModItem.Name))
                return true;

            scale *= MathHelper.Clamp(ModContent.GetInstance<global::CAmod.Configs.UIConfig>().ArcaneAccessoryWorldScale, 0.25f, 2f);
            // Flush the deferred world batch before changing its sampling mode.
            // Keep vanilla item drawing (frames, lighting, tint and position).
            BeginWorldBatch(spriteBatch, SamplerState.LinearClamp);
            return true;
        }

        public override void PostDrawInWorld(Item item, SpriteBatch spriteBatch, Color lightColor,
            Color alphaColor, float rotation, float scale, int whoAmI)
        {
            if ((item.ModItem?.Mod.Name is "CAmod" or "asd") && item.accessory && IsArcaneName(item.ModItem.Name))
                BeginWorldBatch(spriteBatch, Main.DefaultSamplerState);
        }

        private static void BeginWorldBatch(SpriteBatch spriteBatch, SamplerState sampler)
        {
            spriteBatch.End();
            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, sampler,
                DepthStencilState.None, RasterizerState.CullCounterClockwise, null,
                Main.GameViewMatrix.TransformationMatrix);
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
            if (item.ModItem?.Mod.Name is not ("CAmod" or "asd") || !item.accessory || !IsArcaneName(item.ModItem.Name))
                return true;
            // Dimension Gate has its own renderer and per-item config multiplier.
            if (item.ModItem.Name == "DimensionGate") return true;
            DrawInventoryLinear(spriteBatch, TextureAssets.Item[item.type].Value, position, frame, drawColor, 0f,
                origin, scale * Multiplier, SpriteEffects.None, 0f);
            return false;
        }
    }
}