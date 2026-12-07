using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CAmod.Items
{
    public sealed class BrimstoneFlowerAccessory : ModItem
    {
        public override string Texture => "CAmod/Items/BrimstoneFlowerAccessory";
        public override void SetDefaults()
        {
            Item.width = 34; Item.height = 50;
            Item.accessory = true;
            Item.rare = ItemRarityID.Yellow;
            Item.value = Item.sellPrice(gold: 8);
        }
        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            player.GetModPlayer<Players.BrimstoneFlowerAccessoryPlayer>().Equipped = true;
            player.GetCritChance(DamageClass.Magic) += 10f;
        }
        public override void AddRecipes() => CreateRecipe()
            .AddIngredient<SpellScorchBrimstone>()
            .AddIngredient<CalamityMod.Items.Materials.AshesofCalamity>(15)
            .AddIngredient(ItemID.Fireblossom, 5)
            .AddTile(TileID.MythrilAnvil).Register();
    }
}
