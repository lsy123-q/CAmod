using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using CAmod.Players;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
namespace CAmod.Items
{
    public class Aureola : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 32;
            Item.height = 32;
            Item.accessory = true;
            Item.value = Item.sellPrice(gold: 10);
            if (ModLoader.TryGetMod("CalamityMod", out Mod calamity))
            {
                Item.rare = calamity.Find<ModRarity>("BurnishedAuric").Type;
            }
            else
            {
                Item.rare = ItemRarityID.Red;
            }
        }
        public override bool PreDrawInInventory(
    SpriteBatch spriteBatch,
    Vector2 position,
    Rectangle frame,
    Color drawColor,
    Color itemColor,
    Vector2 origin,
    float scale
)
        {
            Texture2D texture = Terraria.GameContent.TextureAssets.Item[Type].Value;

            float forcedScale = scale * 1.12f; // 인벤토리에서 보이는 아이템 크기를 1.35배로 키운다

            spriteBatch.Draw(
                texture,
                position,
                frame,
                drawColor,
                0f,
                origin,
                forcedScale,
                SpriteEffects.None,
                0f
            );

            return false; // 기본 인벤토리 그리기를 막고 직접 그린다
        }
        public override void AddRecipes() => CreateRecipe()
            .AddIngredient<CalamityMod.Items.Accessories.EtherealTalisman>()
            .AddIngredient<CalamityMod.Items.Materials.AuricBar>(5)
            .AddTile<CalamityMod.Tiles.Furniture.CraftingStations.CosmicAnvil>()
            .Register();

        public override bool CanAccessoryBeEquippedWith(Item equippedItem, Item incomingItem, Player player)
        {
            int talisman = ModContent.ItemType<CalamityMod.Items.Accessories.EtherealTalisman>();
            return equippedItem.type != talisman && incomingItem.type != talisman;
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            // Inherit the actual Calamity accessory behavior, including mana utility.
            ModContent.GetInstance<CalamityMod.Items.Accessories.EtherealTalisman>()
                .UpdateAccessory(player, hideVisual);
            player.GetDamage(DamageClass.Magic) += .05f;
            player.GetCritChance(DamageClass.Magic) += 5f;

            // Preserve Aureola's existing +150 mana and -10% mana cost totals.
            player.statManaMax2 += 150 - CalamityMod.Items.Accessories.EtherealTalisman.MaxManaBoost;
            player.manaCost -= .10f - CalamityMod.Items.Accessories.EtherealTalisman.ManaCostReduction;

            player.GetModPlayer<AureolaPlayer>().aureola = true;
        }
    }
}
