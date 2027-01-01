using CAmod.Players;
using Terraria;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CAmod.Items
{
    public abstract class SpellScorchAccessory : ModItem
    {
        protected abstract SpellScorchFlames Flame { get; }
        protected abstract int Rarity { get; }

        public override bool CanAccessoryBeEquippedWith(Item equippedItem, Item incomingItem, Player player)
            => !(equippedItem.ModItem is SpellScorchAccessory && incomingItem.ModItem is SpellScorchAccessory);

        public override void SetDefaults()
        {
            Item.width = 28;
            Item.height = 28;
            Item.accessory = true;
            Item.rare = Rarity;
            Item.value = Item.sellPrice(gold: 5);
        }

        public override bool PreDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame,
            Color drawColor, Color itemColor, Vector2 origin, float scale)
        {
            spriteBatch.Draw(TextureAssets.Item[Type].Value, position, frame, drawColor, 0f,
                origin, scale * 1.2f, SpriteEffects.None, 0f);
            return false;
        }
        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            player.GetModPlayer<SpellScorchPlayer>().Flames |= Flame;
        }
    }

    public class SpellScorchBrimstone : SpellScorchAccessory
    {
        public override string Texture => "CAmod/Items/SpellScorch1";
        protected override SpellScorchFlames Flame => SpellScorchFlames.Brimstone;
        protected override int Rarity => ItemRarityID.Pink;
        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            base.UpdateAccessory(player, hideVisual);
            player.GetModPlayer<BrimstoneFlowerAccessoryPlayer>().Equipped = true;
        }
    }

    public class SpellScorchHoly : SpellScorchAccessory
    {
        public override string Texture => "CAmod/Items/SpellScorch2";
        protected override SpellScorchFlames Flame => SpellScorchFlames.Holy;
        protected override int Rarity => ModContent.RarityType<CalamityMod.Rarities.Turquoise>();
        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            base.UpdateAccessory(player, hideVisual);
            player.GetModPlayer<HolyAsteroidPlayer>().Equipped = true;
        }
    }

    public class SpellScorchGodSlayer : SpellScorchAccessory
    {
        public override string Texture => "CAmod/Items/SpellScorch3";
        protected override SpellScorchFlames Flame => SpellScorchFlames.GodSlayer;
        protected override int Rarity => ModContent.RarityType<CalamityMod.Rarities.CosmicPurple>();
    }

    public class SpellScorchDragonfire : SpellScorchAccessory
    {
        public override string Texture => "CAmod/Items/SpellScorch4";
        protected override SpellScorchFlames Flame => SpellScorchFlames.Dragonfire;
        protected override int Rarity => ModContent.RarityType<CalamityMod.Rarities.BurnishedAuric>();
    }
}
