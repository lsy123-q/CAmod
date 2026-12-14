using System;
using CAmod.Particles;
using Microsoft.Xna.Framework;
using global::CAmod.Internal.ParticleLibrary.Core.V3.Particles;
using CalamityMod.CalPlayer;
using CalamityMod.CalPlayer.Dashes;
using CalamityMod.Items.Accessories;
using CalamityMod.World;
using Terraria;
using Terraria.ModLoader;

namespace CAmod.Players
{
    public sealed class FlameManaWardPlayer : ModPlayer
    {
        public const int MaximumRegenConverted = 40;
        public bool Equipped;
        private float particleCredit;
        // At the 20 HP/s mitigation cap: 6 particles/tick (360/second).
        private const float MaximumParticlesPerTick = 6f;
        private static readonly Color[] SpiralPalette =
        {
            new Color(45, 95, 255),
            new Color(95, 195, 255),
            new Color(35, 235, 220)
        };
        private double vanillaFire, calamityFire, holyFire;
        private int crownRemaining, infectedRemaining, radianceRemaining;
        private int residualFire;
        private bool prepared;

        public override void ResetEffects() => Equipped = false;
        public override void UpdateDead() { prepared = false; particleCredit = 0f; }

        internal void Begin()
        {
            vanillaFire = calamityFire = holyFire = 0d;
            residualFire = 0;
            prepared = false;
            if (!Equipped) particleCredit = 0f;
        }

        internal bool DeferVanilla(bool active, int amount, bool burningBlock)
        {
            if (!Equipped || !active) return active;
            vanillaFire += amount;
            // Burning also slows movement. Only its regeneration damage is deferred.
            if (burningBlock) Player.moveSpeed *= 0.5f;
            return false;
        }

        internal void DeferCalamity(bool active, int amount, bool immune)
        {
            if (active && !immune)
                calamityFire += amount * (CalamityWorld.death ? 1.25d : 1d);
        }

        internal float RemoveDeathFire(float total)
        {
            if (!Equipped) return total;
            double fire = (Player.onFire ? 2d : 0d) + (Player.onFire2 ? 3d : 0d)
                + (Player.burned ? 15d : 0d);
            calamityFire += fire;
            return total - (float)fire;
        }

        internal float DeferManaBurn(float signedRegen)
        {
            if (!Equipped || signedRegen >= 0f) return signedRegen;
            calamityFire -= signedRegen;
            return 0f;
        }

        internal float ApplyModifier(float amount, bool subtract)
        {
            if (Equipped)
                calamityFire = subtract ? calamityFire - (int)(calamityFire * amount)
                    : (int)(calamityFire * amount);
            return amount;
        }

        internal void Prepare(CalamityPlayer cal)
        {
            if (!Equipped) return;
            prepared = true;
            // Include Holy Inferno before assigning the shared free mitigation budget.
            holyFire = cal.holyInferno
                ? Math.Min(200, (int)((cal.hInfernoBoost + 1d) * (CalamityWorld.death ? 1.25d : 1d))) : 0;
            bool regularFireImmune = (cal.silvaCountdown > 0 && cal.hasSilvaEffect && cal.silvaSet)
                || (cal.LastUsedDashID == GodslayerArmorDash.ID && Player.dashDelay < 0);
            double fire = (regularFireImmune ? 0d : vanillaFire + calamityFire) + holyFire;
            crownRemaining = Reserve(cal.crownJewel ? CrownJewel.ReducedDoTAmount : 0, ref fire);
            infectedRemaining = Reserve(cal.infectedJewel ? InfectedJewel.ReducedDoTAmount : 0, ref fire);
            radianceRemaining = Reserve(cal.purity ? Radiance.ReducedDoTAmount : 0, ref fire);
            residualFire = Math.Max(0, (int)fire);
        }

        private static int Reserve(int protection, ref double fire)
        {
            int used = Math.Min(protection, (int)Math.Ceiling(fire));
            fire = Math.Max(0d, fire - used);
            return protection - used;
        }

        internal int RemainingProtection(int original, int source) => !Equipped || !prepared ? original
            : source == 0 ? crownRemaining : source == 1 ? infectedRemaining : radianceRemaining;

        internal bool DeferInferno(CalamityPlayer cal)
        {
            if (!Equipped || !prepared) return false;
            if (cal.holyInferno) cal.hInfernoBoost++;
            else cal.hInfernoBoost = 0;
            return true;
        }

        internal void ApplyFire()
        {
            if (!Equipped || !prepared) return;
            // Two lifeRegen units equal 1 HP/sec. Free mitigation, no mana handling.
            int converted = Math.Min(MaximumRegenConverted, residualFire);
            residualFire -= converted;
            EmitWardSpiral(converted);
            // Fully blocked fire never zeros existing regeneration or its recovery timer.
            if (residualFire > 0)
            {
                if (holyFire > 0d) Player.nebulaLevelLife = 0;
                if (Player.lifeRegen > 0) Player.lifeRegen = 0;
                Player.lifeRegenTime = 0f;
                Player.lifeRegen -= residualFire;
            }
        }

        private void EmitWardSpiral(int converted)
        {
            if (converted <= 0 || Main.dedServ || !Player.active || Player.dead
                || FlameWardSpiralSystem.Buffer == null || FlameWardSpiralSystem.FrontBuffer == null)
            {
                particleCredit = 0f;
                return;
            }

            // converted is actual prevented damage in regen units: 2 units = 1 HP/s.
            // Fractional credit keeps small debuffs proportional instead of rounding up.
            particleCredit += MaximumParticlesPerTick * converted / MaximumRegenConverted;
            int count = (int)particleCredit;
            particleCredit -= count;
            for (int i = 0; i < count; i++)
            {
                Vector2 position = Player.Center + new Vector2(
                    Main.rand.NextFloat(-Player.width * 0.5f, Player.width * 0.5f),
                    Main.rand.NextFloat(-Player.height * 0.5f, Player.height * 0.5f))
                    + new Vector2(-Player.direction * 2f, 0f);
                Vector2 velocity = Main.rand.NextVector2Unit() * Main.rand.NextFloat(0.8f, 1.8f);
                float colorPosition = Main.GlobalTimeWrappedHourly * 0.65f + Main.rand.NextFloat(0.3f);
                int index = (int)colorPosition;
                Color color = Color.Lerp(SpiralPalette[index % SpiralPalette.Length],
                    SpiralPalette[(index + 1) % SpiralPalette.Length], colorPosition - index);
                float size = Main.rand.NextFloat(6f, 12f) * 1.3f;
                var buffer = Main.rand.NextBool(4)
                    ? FlameWardSpiralSystem.FrontBuffer : FlameWardSpiralSystem.Buffer;
                buffer.Create(new ParticleInfo(
                    new System.Numerics.Vector2(position.X, position.Y),
                    new System.Numerics.Vector2(velocity.X, velocity.Y),
                    Main.rand.NextFloat(MathHelper.TwoPi),
                    new System.Numerics.Vector2(size, size), color,
                    Main.rand.Next(50, 81) / 2, 0f, 0f, 0f, 0f, Player.direction));
            }
        }

        internal bool RegenBlockingFire(bool active) =>
            active && (!Equipped || !prepared || residualFire > 0);
    }
}
