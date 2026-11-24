using System;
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
        public override string Texture => "CAmod/Items/SpellScorch1";
        private static readonly string[] IconLayers =
        {
            "CAmod/Items/SpellScorch1", "CAmod/Items/SpellScorch2",
            "CAmod/Items/SpellScorch3", "CAmod/Items/SpellScorch4"
        };

        private static void DrawLayeredIcon(SpriteBatch batch, Vector2 position,
            Color color, float rotation, float scale)
        {
            // 4 seconds per turn; phases pi/2, pi, 3pi/2 and 2pi.
            float angle = Main.GlobalTimeWrappedHourly * MathHelper.PiOver2;
            for (int i = 0; i < IconLayers.Length; i++)
            {
                Texture2D texture = ModContent.Request<Texture2D>(IconLayers[i]).Value;
                float opacity = (MathF.Sin(angle + MathHelper.PiOver2 * (i + 1)) + 1f) * 0.5f;
                batch.Draw(texture, position, null, color * opacity, rotation,
                    texture.Size() * 0.5f, scale, SpriteEffects.None, 0f);
            }
        }

        public override bool PreDrawInInventory(SpriteBatch spriteBatch, Vector2 position,
            Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale)
        {
            DrawLayeredIcon(spriteBatch, position, drawColor, 0f, scale);
            return false;
        }

        public override bool PreDrawInWorld(SpriteBatch spriteBatch, Color lightColor,
            Color alphaColor, ref float rotation, ref float scale, int whoAmI)
        {
            DrawLayeredIcon(spriteBatch, Item.Center - Main.screenPosition,
                Item.GetAlpha(lightColor), rotation, scale);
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
