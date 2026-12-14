using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using CAmod.Players;
using CalamityMod.Tiles.Furniture.CraftingStations;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CAmod.Items
{
    public class WorldBurner : ModItem
    {
        public override string Texture => "CAmod/Items/WorldBurner";

        public override bool PreDrawInInventory(SpriteBatch spriteBatch, Vector2 position,
            Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale)
        {
            global::CAmod.Globals.ArcaneIconRendering.DrawInventoryLinear(spriteBatch,
                Terraria.GameContent.TextureAssets.Item[Type].Value, position, frame, drawColor,
                0f, origin, scale, SpriteEffects.None, 0f);
            return false;
        }

        public override bool PreDrawInWorld(SpriteBatch spriteBatch, Color lightColor,
            Color alphaColor, ref float rotation, ref float scale, int whoAmI)
        {
            Texture2D texture = Terraria.GameContent.TextureAssets.Item[Type].Value;
            var state = new global::CAmod.Internal.ParticleLibrary.Core.SpriteBatchState(spriteBatch);
            if (state.BeginCalled) spriteBatch.End();
            try
            {
                spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp,
                    DepthStencilState.None, RasterizerState.CullCounterClockwise, null,
                    Main.GameViewMatrix.TransformationMatrix);
                spriteBatch.Draw(texture, Item.Center - Main.screenPosition, null, Item.GetAlpha(lightColor),
                    rotation, texture.Size() * .5f, scale, SpriteEffects.None, 0f);
                spriteBatch.End();
            }
            finally
            {
                if (state.BeginCalled) global::CAmod.Internal.ParticleLibrary.Core.SpriteBatchState.Apply(spriteBatch, in state);
            }
            return false;
        }

        public override void SetDefaults()
        {
            Item.width = 32;
            Item.height = 32;
            Item.accessory = true;
            Item.value = Item.sellPrice(gold: 10);
            Item.rare = ModContent.RarityType<CalamityMod.Rarities.BurnishedAuric>();
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            player.GetModPlayer<WorldBurnerPlayer>().worldBurner = true;
            player.GetModPlayer<FlameManaWardPlayer>().Equipped = true;
            player.statManaMax2 += 50;
            // Share the series' single +15% damage / +5 crit bonus, including when
            // equipped alongside a component. Projectile debuffs retain five seconds.
            player.GetModPlayer<SpellScorchPlayer>().Flames |= SpellScorchFlames.Brimstone
                | SpellScorchFlames.Holy | SpellScorchFlames.GodSlayer | SpellScorchFlames.Dragonfire;
        }

        public override void AddRecipes() => CreateRecipe()
            .AddIngredient<SpellScorchBrimstone>()
            .AddIngredient<SpellScorchHoly>()
            .AddIngredient<SpellScorchGodSlayer>()
            .AddIngredient<SpellScorchDragonfire>()
            .AddIngredient<CalamityMod.Items.Materials.AuricBar>(5)
            .AddTile<CosmicAnvil>()
            .Register();
    }
}
