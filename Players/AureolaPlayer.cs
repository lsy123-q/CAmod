using Terraria;
using Terraria.ModLoader;

namespace CAmod.Players
{
    public sealed class AureolaPlayer : ModPlayer
    {
        public bool aureola;
        public override void ResetEffects() => aureola = false;

        public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone)
        {
            ApplyRebuke(target, damageDone);
        }

        public override void OnHitNPCWithProj(Projectile projectile, NPC target, NPC.HitInfo hit, int damageDone)
        {
            // Do not attribute other players, NPC shots or traps to this wearer.
            if (projectile.owner != Player.whoAmI || !projectile.friendly
                || projectile.hostile || projectile.npcProj || projectile.trap)
                return;

            ApplyRebuke(target, damageDone);
        }

        private void ApplyRebuke(NPC target, int damageDone)
        {
            if (!aureola || !Player.active || Player.dead || damageDone <= 0
                || target.friendly || target.dontTakeDamage)
                return;

            target.AddBuff(ModContent.BuffType<global::CalamityMod.Buffs.DamageOverTime.AuricRebuke>(), 180);
        }
    }
}
