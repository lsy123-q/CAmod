using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CAmod.Items
{
    public sealed class MagicAccelerator : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = Item.height = 52;
            Item.accessory = true;
            Item.rare = ItemRarityID.Pink;
            Item.value = Item.sellPrice(gold: 5);
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
            => player.GetModPlayer<Players.MagicAcceleratorPlayer>().Equipped = true;

        public override void AddRecipes()
            => CreateRecipe().AddIngredient(ItemID.SoulofSight, 10)
                .AddIngredient<CalamityMod.Items.Materials.CryonicBar>(15)
                .AddTile(TileID.MythrilAnvil).Register();
    }
}
