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
        public override string Texture => "CAmod/Items/WorldBurnerLayer1";

        private static ReLogic.Content.Asset<Texture2D>[] layers;

        private static ReLogic.Content.Asset<Texture2D>[] LayerTextures
        {
            get
            {
                layers ??= new[]
                {
                    ModContent.Request<Texture2D>("CAmod/Items/WorldBurnerLayer1"),
                    ModContent.Request<Texture2D>("CAmod/Items/WorldBurnerLayer2"),
                    ModContent.Request<Texture2D>("CAmod/Items/WorldBurnerLayer3"),
                    ModContent.Request<Texture2D>("CAmod/Items/WorldBurnerLayer4")
                };
                return layers;
            }
        }

        public override void Unload() => layers = null;

        public override bool PreDrawInInventory(SpriteBatch spriteBatch, Vector2 position,
            Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale)
        {
            var state = new global::CAmod.Internal.ParticleLibrary.Core.SpriteBatchState(spriteBatch);
            if (state.BeginCalled) spriteBatch.End();
            try
            {
                spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp,
                    DepthStencilState.None, RasterizerState.CullCounterClockwise, null, Main.UIScaleMatrix);
                DrawLayers(spriteBatch, position, drawColor, 0f, scale);
                spriteBatch.End();
            }
            finally
            {
                if (state.BeginCalled) global::CAmod.Internal.ParticleLibrary.Core.SpriteBatchState.Apply(spriteBatch, in state);
            }
            return false;
        }

        public override bool PreDrawInWorld(SpriteBatch spriteBatch, Color lightColor,
            Color alphaColor, ref float rotation, ref float scale, int whoAmI)
        {
            var state = new global::CAmod.Internal.ParticleLibrary.Core.SpriteBatchState(spriteBatch);
            if (state.BeginCalled) spriteBatch.End();
            try
            {
                spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp,
                    DepthStencilState.None, RasterizerState.CullCounterClockwise, null,
                    Main.GameViewMatrix.TransformationMatrix);
                DrawLayers(spriteBatch, Item.Center - Main.screenPosition, Item.GetAlpha(lightColor), rotation, scale);
                spriteBatch.End();
            }
            finally
            {
                if (state.BeginCalled) global::CAmod.Internal.ParticleLibrary.Core.SpriteBatchState.Apply(spriteBatch, in state);
            }
            return false;
        }

        private static void DrawLayers(SpriteBatch spriteBatch, Vector2 position, Color color, float rotation, float scale)
        {
            var textures = LayerTextures;
            float time = Main.GlobalTimeWrappedHourly * MathHelper.PiOver2;
            for (int i = 0; i < textures.Length; i++)
            {
                // Four simultaneous layers, each a quarter-cycle apart; one cycle takes four seconds.
                float opacity = .5f + .5f * System.MathF.Sin(time + i * MathHelper.PiOver2);
                Texture2D texture = textures[i].Value;
                spriteBatch.Draw(texture, position, null, color * opacity, rotation,
                    texture.Size() * .5f, scale, SpriteEffects.None, 0f);
            }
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
