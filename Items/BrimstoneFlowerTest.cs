using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CAmod.Items
{
    public sealed class BrimstoneFlowerTest : ModItem
    {
        public override string Texture => "CAmod/Items/BrimstoneTome";
        public override void SetDefaults()
        {
            Item.width = 40; Item.height = 48;
            Item.useTime = Item.useAnimation = 25;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.noMelee = true;
            Item.autoReuse = true;
            Item.shoot = ModContent.ProjectileType<Projectiles.BrimstoneFlower>();
            Item.shootSpeed = 6f;
            Item.rare = ItemRarityID.Pink;
        }
    }
}
