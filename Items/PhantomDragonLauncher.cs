using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CAmod.Items
{
    // Preserve the existing CAmod item identity while replacing Dragon Master with Unlimited.
    public class PhantomDragonLauncher : ModItem
    {
        public override string Texture => "CAmod/Items/Borderless";
        public override void SetDefaults()
        {
            Item.width = Item.height = 32;
            Item.accessory = true;
            Item.rare = ModContent.RarityType<global::CAmod.Rarities.ArcaneCosmic>();
            Item.value = global::CAmod.Globals.ArcaneAccessoryPricing.GetValue();
        }
        public override void UpdateAccessory(Player player, bool hideVisual)
            => player.GetModPlayer<global::CAmod.Players.UnlimitedPlayer>().Equipped = true;
        public override bool CanAccessoryBeEquippedWith(Item equippedItem, Item incomingItem, Player player)
        {
            int heart = ModContent.ItemType<CalamityMod.Items.Accessories.DraedonsHeart>();
            return equippedItem.type != heart && incomingItem.type != heart;
        }
        public override bool PreDrawTooltipLine(DrawableTooltipLine line, ref int yOffset)
        {
            if (line.Mod == "Terraria" && line.Name == "ItemName")
            {
                global::CAmod.Rarities.ArcaneUnlimited.Draw(Item, line);
                return false;
            }
            return true;
        }
        public override void AddRecipes()
            => CreateRecipe().AddIngredient<Materials.AncientEmblem>()
                .AddIngredient<CalamityMod.Items.Materials.CryonicBar>(45)
                .AddIngredient<CalamityMod.Items.Materials.EssenceofEleum>(10)
                .AddTile(TileID.DemonAltar).Register();
    }
}
