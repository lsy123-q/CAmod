
using CAmod.Projectiles;
using CAmod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CAmod.Items.Weapons
{
    public class Lazhar : ModItem 
    {
       
        public override void SetDefaults()
        {
            Item.width = 42;
            Item.height = 20;
            Item.damage = 90;
            Item.DamageType = DamageClass.Magic;
            Item.mana = 4;
            Item.useTime = 9;
            Item.useAnimation = 9;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.knockBack = 5f;
            
            Item.rare = ItemRarityID.Red;
            Item.UseSound = SoundID.Item12;
            Item.autoReuse = true;
            Item.shootSpeed = 15f;
            Item.shoot = ModContent.ProjectileType<YharonFireBeamTest>();
        }

        public override bool Shoot(Player player, Terraria.DataStructures.EntitySource_ItemUse_WithAmmo source,
            Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            var settings = player.GetModPlayer<YharonFireBeamPlayer>();
            // Original Lazhar adds independently quantized velocity noise on both axes.
            int steps = System.Math.Clamp(settings.LazharSpreadSteps, 0, 1000);
            velocity.X += Main.rand.Next(-steps, steps + 1) * settings.LazharSpreadVelocityStep;
            velocity.Y += Main.rand.Next(-steps, steps + 1) * settings.LazharSpreadVelocityStep;
            if (velocity.LengthSquared() < .0001f) velocity = new Vector2(player.direction, 0);
            float angle = velocity.ToRotation();
            LazharHoldout.SpawnIfNeeded(player, source, velocity);
            Vector2 direction = angle.ToRotationVector2();
            Vector2 muzzle = LazharHoldout.GripPosition(player, angle) + direction * settings.LazharLaserSpawnDistance;
            if (player.whoAmI == Main.myPlayer)
                Projectile.NewProjectile(source, muzzle, direction * Item.shootSpeed, type, damage, knockback, player.whoAmI);
            return false;
        }

        public override void AddRecipes()
        {
            CreateRecipe().
                AddIngredient(ItemID.SpaceGun).
                AddIngredient(ItemID.HeatRay).
                AddIngredient(ItemID.FragmentSolar, 6).
                AddTile(TileID.LunarCraftingStation).
                Register();
        }
    }
}
