using System;
using CalamityMod.Buffs.DamageOverTime;
using Terraria;
using Terraria.ModLoader;

namespace CAmod.Players
{
    [Flags]
    public enum SpellScorchFlames
    {
        None = 0,
        Brimstone = 1,
        Holy = 2,
        GodSlayer = 4,
        Dragonfire = 8
    }

    public class SpellScorchPlayer : ModPlayer
    {
        public SpellScorchFlames Flames;
        private const int DebuffDuration = 5 * 60;

        public override void ResetEffects() => Flames = SpellScorchFlames.None;

        public override void PostUpdateEquips()
        {
            // All four accessories share one stat bonus; each keeps its own debuff.
            if (Flames == SpellScorchFlames.None)
                return;

            Player.GetDamage(DamageClass.Magic) += 0.15f;
            Player.GetCritChance(DamageClass.Magic) += 5f;
        }

        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
        {
            // ModPlayer projectile-hit hooks execute on the projectile owner's client.
            // CountsAsClass also accepts damage classes inheriting magic effects.
            if (Flames == SpellScorchFlames.None || proj.owner != Player.whoAmI
                || !proj.CountsAsClass(DamageClass.Magic) || damageDone <= 0
                || target.friendly || target.dontTakeDamage)
                return;

            if ((Flames & SpellScorchFlames.Brimstone) != 0)
                target.AddBuff(ModContent.BuffType<BrimstoneFlames>(), DebuffDuration);
            if ((Flames & SpellScorchFlames.Holy) != 0)
                target.AddBuff(ModContent.BuffType<HolyFlames>(), DebuffDuration);
            if ((Flames & SpellScorchFlames.GodSlayer) != 0)
                target.AddBuff(ModContent.BuffType<GodSlayerInferno>(), DebuffDuration);
            if ((Flames & SpellScorchFlames.Dragonfire) != 0)
                target.AddBuff(ModContent.BuffType<Dragonfire>(), DebuffDuration);
        }
    }
}
