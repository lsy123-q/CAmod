using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace CAmod.Globals
{
    public sealed class MagicAcceleratorProjectile : GlobalProjectile
    {
        public override bool InstancePerEntity => true;
        private bool boosted, swept;
        private Vector2 movementStart;
        public override void OnSpawn(Projectile projectile, Terraria.DataStructures.IEntitySource source)
        {
            if (projectile.ModProjectile is CalamityMod.Projectiles.Magic.MagneticOrb
                && projectile.owner >= 0 && projectile.owner < Main.maxPlayers
                && Main.player[projectile.owner].GetModPlayer<Players.MagicAcceleratorPlayer>().Equipped)
                projectile.velocity *= 1.5f;
        }

        public override bool PreAI(Projectile projectile)
        {
            // Let AI see its normal velocity, preventing exponential growth and preserving acceleration.
            if (boosted) projectile.velocity /= 1.5f;
            boosted = swept = false;
            return true;
        }

        public override void PostAI(Projectile projectile)
        {
            if (projectile.owner < 0 || projectile.owner >= Main.maxPlayers
                || !Main.player[projectile.owner].active
                || !Main.player[projectile.owner].GetModPlayer<Players.MagicAcceleratorPlayer>().Equipped
                || !projectile.friendly || projectile.hostile
                || !projectile.CountsAsClass(DamageClass.Magic)
                || Systems.MagicAcceleratorMagnetSystem.IsMagnetProjectile(projectile)
                || !ProjectileLoader.ShouldUpdatePosition(projectile)) return;

            projectile.velocity *= 1.5f;
            boosted = true;
            movementStart = projectile.Center;
            swept = true;
        }

        public override bool? Colliding(Projectile projectile, Rectangle projHitbox, Rectangle targetHitbox)
        {
            if (!swept || projHitbox.Intersects(targetHitbox)) return null;
            // Respect weapons that define their own laser, arc, or other non-rectangular hitboxes.
            if (projectile.ModProjectile?.Colliding(projHitbox, targetHitbox) != null) return null;
            Vector2 end = projHitbox.Center.ToVector2();
            Vector2 delta = end - movementStart;
            if (System.Math.Abs(delta.X) <= projHitbox.Width
                && System.Math.Abs(delta.Y) <= projHitbox.Height) return null;
            if (delta.LengthSquared() > 4096f * 4096f) return null; // Teleports are not flight paths.

            // Swept AABB: raycast the center against a target expanded by the projectile half extents.
            Vector2 min = targetHitbox.TopLeft() - new Vector2(projHitbox.Width, projHitbox.Height) * .5f;
            Vector2 max = targetHitbox.BottomRight() + new Vector2(projHitbox.Width, projHitbox.Height) * .5f;
            float enter = 0f, exit = 1f;
            if (!Clip(movementStart.X, delta.X, min.X, max.X, ref enter, ref exit)
                || !Clip(movementStart.Y, delta.Y, min.Y, max.Y, ref enter, ref exit)) return null;
            Vector2 contact = movementStart + delta * enter;
            if (projectile.tileCollide && !Collision.CanHitLine(movementStart, 1, 1, contact, 1, 1)) return null;
            return true;
        }

        private static bool Clip(float origin, float direction, float min, float max, ref float enter, ref float exit)
        {
            if (System.Math.Abs(direction) < .00001f) return origin >= min && origin <= max;
            float a = (min - origin) / direction, b = (max - origin) / direction;
            if (a > b) (a, b) = (b, a);
            enter = System.Math.Max(enter, a);
            exit = System.Math.Min(exit, b);
            return enter <= exit;
        }
    }
}
