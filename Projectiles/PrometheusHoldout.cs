using System;
using CAmod.Items.Weapons;

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CAmod.Projectiles
{
    // Visual only: the item retains its original firing cadence, mana cost and attacks.
    public sealed class PrometheusHoldout : ModProjectile
    {
        private bool aimInitialized;
        public override string Texture => "CAmod/Items/Weapons/DivineRetribution";

        public override void SetStaticDefaults()
            => ProjectileID.Sets.HeldProjDoesNotUsePlayerGfxOffY[Type] = true;

        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 2;
            Projectile.friendly = Projectile.hostile = false;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 2;
            Projectile.hide = true;
            Projectile.netImportant = true;
        }

        public override bool? CanDamage() => false;
        public override bool ShouldUpdatePosition() => false;

        internal static void SpawnIfNeeded(Player player, IEntitySource source, Vector2 aim)
        {
            if (player.whoAmI != Main.myPlayer) return;
            int type = ModContent.ProjectileType<PrometheusHoldout>();
            // Do not depend on the once-per-update owned count during rapid/repeated shots.
            foreach (Projectile active in Main.ActiveProjectiles)
                if (active.owner == player.whoAmI && active.type == type) return;
            if (!float.IsFinite(aim.X) || !float.IsFinite(aim.Y) || aim.LengthSquared() < .0001f)
                aim = new Vector2(player.direction, 0f);
            float angle = MathF.Atan2(aim.Y, aim.X);
            Projectile.NewProjectile(source, player.MountedCenter, Vector2.Zero, type, 0, 0f,
                player.whoAmI, angle, PrometheusSettings.WeaponDistance,
                PrometheusSettings.WeaponOffsetY);
        }

        internal static Vector2 PlacementOffset(float angle, float distance)
            => new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * distance;

        internal static int Facing(float angle, int fallback)
        {
            float x = MathF.Cos(angle);
            return MathF.Abs(x) < .001f ? fallback : (x > 0f ? 1 : -1);
        }

        internal static void DrawPose(float angle, int facing, float gravity, Vector2 size,
            out float rotation, out Vector2 origin, out SpriteEffects effects)
        {
            bool flip = (facing < 0) != (gravity < 0f);
            // Mirror the grip along with the image, then rotate its diagonal axis to aim.
            origin = new Vector2(5f, flip ? 5f : size.Y - 5f);
            float diagonal = MathF.Atan2(Math.Max(1f, size.Y - 10f), Math.Max(1f, size.X - 10f));
            rotation = angle + (flip ? -diagonal : diagonal);
            effects = flip ? SpriteEffects.FlipVertically : SpriteEffects.None;
        }

        public override void AI()
        {
            Player player = Main.player[Projectile.owner];
            if (!player.active || player.dead || player.CCed || player.noItems
                || player.HeldItem.type != ModContent.ItemType<DivineRetribution>()
                || player.itemAnimation <= 0)
            {
                Projectile.Kill();
                return;
            }

            if (Projectile.owner == Main.myPlayer)
            {
                Vector2 mouse = Main.MouseWorld;
                if (player.gravDir < 0f)
                    mouse.Y = Main.screenPosition.Y + Main.screenHeight - Main.mouseY;
                Vector2 aim = mouse - player.RotatedRelativePoint(player.MountedCenter, true);
                float angle = aim.LengthSquared() > .0001f && float.IsFinite(aim.X) && float.IsFinite(aim.Y)
                    ? MathF.Atan2(aim.Y, aim.X) : Projectile.ai[0];
                float distance = PrometheusSettings.WeaponDistance;
                float offsetY = PrometheusSettings.WeaponOffsetY;
                if (MathF.Abs(MathHelper.WrapAngle(angle - Projectile.ai[0])) > .005f
                    || MathF.Abs(distance - Projectile.ai[1]) > .001f
                    || MathF.Abs(offsetY - Projectile.ai[2]) > .001f)
                {
                    Projectile.ai[0] = angle;
                    Projectile.ai[1] = distance;
                    Projectile.ai[2] = offsetY;
                    Projectile.netUpdate = true;
                }
            }

            Projectile.timeLeft = 2;
            if (!aimInitialized)
            {
                Projectile.rotation = Projectile.ai[0];
                aimInitialized = true;
            }
            Projectile.rotation = Projectile.rotation.AngleLerp(Projectile.ai[0],
                PrometheusSettings.AimLerpSpeed);
            Projectile.direction = Projectile.spriteDirection = Facing(Projectile.rotation, player.direction);
            player.ChangeDir(Projectile.direction);
            UpdatePlacement(player);
            player.heldProj = Projectile.whoAmI;
            player.itemLocation = Projectile.Center;
            player.itemRotation = MathHelper.WrapAngle(Projectile.rotation - (player.direction < 0 ? MathHelper.Pi : 0f));
            player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Quarter,
                Projectile.rotation * player.gravDir - MathHelper.PiOver2);
            player.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.Full,
                Projectile.rotation * player.gravDir - MathHelper.PiOver2
                    + 0.3f * player.direction * player.gravDir);
        }

        private void UpdatePlacement(Player player)
            => Projectile.Center = player.RotatedRelativePoint(player.MountedCenter, true)
                + PlacementOffset(Projectile.rotation, Projectile.ai[1])
                + new Vector2(0f, Projectile.ai[2]);

        public override bool PreDraw(ref Color lightColor)
        {
            Player player = Main.player[Projectile.owner];
            // Evaluate the anchor at draw time too, so movement/step smoothing cannot lag a frame.
            UpdatePlacement(player);
            Texture2D texture = TextureAssets.Projectile[Type].Value;
            float night = Systems.PrometheusAppearanceSystem.NightBlend;
            DrawPose(Projectile.rotation, Projectile.spriteDirection, player.gravDir, texture.Size(),
                out float rotation, out Vector2 origin, out SpriteEffects effects);
            Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, null, lightColor * (1f - night),
                rotation, origin, player.GetAdjustedItemScale(player.HeldItem), effects, 0);
            Texture2D nightTexture = Systems.PrometheusAppearanceSystem.NightWeapon.Value;
            // Both poses use the same smoothed angle and grip distance.
            DrawPose(Projectile.rotation, Projectile.spriteDirection, player.gravDir, nightTexture.Size(),
                out rotation, out origin, out effects);
            Main.EntitySpriteDraw(nightTexture, Projectile.Center - Main.screenPosition, null, lightColor * night,
                rotation, origin, player.GetAdjustedItemScale(player.HeldItem), effects, 0);
            return false;
        }
    }
}
