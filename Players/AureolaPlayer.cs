using Terraria;
using Terraria.ModLoader;
namespace CAmod.Players
{
    public sealed class AureolaPlayer : ModPlayer
    {
        public bool aureola;
        public override void ResetEffects() => aureola = false;
        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (aureola && damageDone > 0)
                target.AddBuff(ModContent.BuffType<global::CalamityMod.Buffs.DamageOverTime.AuricRebuke>(), 180);
        }
    }
}
