using System;
using CAmod.Particles;
using ParticleLibrary.Core.V3.Particles;
using ParticleLibrary.Utilities;
using Terraria.GameContent;
using CAmod.Players;
using CAmod.Projectiles;
using CalamityMod.NPCs.CalClone;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace CAmod.Items
{
    public sealed class BrimstoneTome : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 40;
            Item.height = 48;
            Item.damage = 100;
            Item.DamageType = DamageClass.Magic;
            Item.mana = 12;
            Item.useTime = Item.useAnimation = 25;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.noMelee = true;
            Item.autoReuse = true;
            Item.knockBack = 2f;
            Item.shoot = ModContent.ProjectileType<BrimstoneTomeBolt>();
            Item.shootSpeed = 6f;
            Item.UseSound = CalamitasClone.CalamitousFireballSound;
            Item.rare = ItemRarityID.Pink;
            Item.value = Item.sellPrice(gold: 5);
        }
        private Vector2 WeaponCenter(Player player, Vector2 aim)
        {
            // Only halve the aim-vector hold radius (10 -> 5); do not shift the sprite origin.
            float halfWidth = TextureAssets.Item[Type].Value.Width * Item.scale * .5f;
            return player.RotatedRelativePoint(player.MountedCenter) + aim * (10f * .5f + halfWidth);
        }
        public override void UseStyle(Player player, Rectangle heldItemFrame)
        {
            Vector2 aim = new Vector2(MathF.Cos(player.itemRotation), MathF.Sin(player.itemRotation)) * player.direction;
            // Preserve vanilla hand/sprite placement, including its Y offset.
            // Only retract the original 10px aim-direction radius by half.
            player.itemLocation -= aim * 5f;
        }
        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
            Vector2 velocity, int type, int damage, float knockback)
        {
            if (!Main.dedServ)
            {
                float aimRot = velocity.ToRotation();
                // Flame Echo's exact 75-point astroid: 16px particles, 45 ticks, speed 5 * .65.
                for (int i = 0; i < 75; i++)
                {
                    float angle = MathHelper.TwoPi * i / 75f;
                    Vector2 puff = new Vector2(MathF.Pow(MathF.Cos(angle), 3), MathF.Pow(MathF.Sin(angle), 3))
                        .RotatedBy(aimRot) * (5f * .65f);
                    Color color = Main.rand.NextBool() ? new Color(255, 210, 80) : new Color(255, 230, 130);
                    BrimstoneTomeMaskSystem.Create(new ParticleInfo(position.ToNumerics(), puff.ToNumerics(),
                        Main.rand.NextFloat(MathHelper.TwoPi), new System.Numerics.Vector2(16f), 1f, Color.White, 45));
                }
            }
            return true;
        }
        public override void ModifyShootStats(Player player, ref Vector2 position, ref Vector2 velocity,
            ref int type, ref int damage, ref float knockback)
        {
            float speed = BrimstoneTomeBolt.Safe(player.GetModPlayer<BrimstoneTomePlayer>().BBBProjectileInitialSpeed, 6f, 0f, 100f);
            velocity = velocity.SafeNormalize(Vector2.UnitX * player.direction) * speed;
            position = WeaponCenter(player, velocity.SafeNormalize(Vector2.UnitX * player.direction));
        }
        public override void AddRecipes() => CreateRecipe()
            .AddIngredient(ItemID.Book)
            .AddIngredient<CalamityMod.Items.Materials.EssenceofHavoc>(5)
            .AddTile(TileID.MythrilAnvil)
            .Register();
    }
}
