using global::CAmod.Internal.ParticleLibrary.Utilities;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CAmod.Projectiles
{
    public sealed class UnlimitedBonusHit : ModProjectile
    {
        private bool processed;
        public override string Texture => "Terraria/Images/Projectile_0";
        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 2;
            Projectile.friendly = Projectile.hostile = false;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 2;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.DamageType = DamageClass.Magic;
        }
        // Apply the same visual hitbox correction to placement and size/speed scaling.
        private static float GetImpactHitboxMultiplier(NPC target)
        {
            if (target.type == ModContent.NPCType<CalamityMod.NPCs.Ravager.RavagerBody>() ||
                target.type == ModContent.NPCType<CalamityMod.NPCs.Crabulon.Crabulon>())
                return .75f;
            if (target.type == ModContent.NPCType<CalamityMod.NPCs.Providence.Providence>() ||
                target.type == ModContent.NPCType<CalamityMod.NPCs.Leviathan.Leviathan>() ||
                target.type == ModContent.NPCType<CalamityMod.NPCs.AstrumAureus.AstrumAureus>())
                return .67f;
            return 1f;
        }
        public override bool PreDraw(ref Color lightColor) => false;
        public override void AI()
        {
            if (global::CAmod.Systems.UnlimitedNamelessCompatibilitySystem.IsSuppressed)
            {
                Projectile.Kill();
                return;
            }
            if (Main.dedServ || processed) return;
            processed = true;
            int index = (int)Projectile.ai[0];
            if (index >= 0 && index < Main.maxNPCs)
            {
                NPC target = Main.npc[index];
                if (target.active && target.life > 0 && !target.dontTakeDamage && Projectile.damage > 0)
                {
                    var hit = new NPC.HitInfo { Damage = Projectile.damage, Knockback = 0f,
                        HitDirection = 0, Crit = false, HideCombatText = true, DamageType = DamageClass.Magic };
                    if (Projectile.owner == Main.myPlayer)
                    {
                        int actualDamage = target.StrikeNPC(hit);
                        Main.player[Projectile.owner].GetModPlayer<global::CAmod.Players.BossFightTimerPlayer>().RecordUnlimitedDamage(actualDamage);
                        Main.player[Projectile.owner].addDPS(hit.Damage);
                        if (Main.netMode == NetmodeID.MultiplayerClient) NetMessage.SendStrikeNPC(target, ref hit);
                    }
                    else
                        global::CAmod.Systems.BonusHitEffects.PlayBonusHitSound(target.Center);
                    var settings = Main.player[Projectile.owner].GetModPlayer<global::CAmod.Players.UnlimitedPlayer>();
                    global::CAmod.Particles.UnlimitedDamageTextSystem.Spawn(target.getRect(), hit.Damage, settings);
                    float spawnExtent = GetImpactHitboxMultiplier(target);
                    Vector2 origin = target.Center + new Vector2(
                        Main.rand.NextFloat(-target.width * spawnExtent * .5f, target.width * spawnExtent * .5f),
                        Main.rand.NextFloat(-target.height * spawnExtent * .5f, target.height * spawnExtent * .5f));
                    float referenceWidth = float.IsFinite(settings.ImpactReferenceWidth) ? System.Math.Max(1f, settings.ImpactReferenceWidth) : 55f;
                    float growthRate = float.IsFinite(settings.ImpactHitboxGrowth) ? System.Math.Max(0f, settings.ImpactHitboxGrowth) : .1f;
                    float scaleLimit = float.IsFinite(settings.ImpactHitboxScaleMax) ? System.Math.Max(1f, settings.ImpactHitboxScaleMax) : 97f / 55f;
                    float effectiveWidth = target.width * spawnExtent;
                    float hitboxScale = System.Math.Clamp(1f + System.Math.Max(0f, effectiveWidth / referenceWidth - 1f) * growthRate, 1f, scaleLimit);
                    int count = (int)System.Math.Round(System.Math.Clamp(settings.ImpactParticleCount, 0f, 20000f));
                    for (int i = 0; i < count; i++)
                    {
                        float speed = Main.rand.NextFloat(System.Math.Max(0f, settings.ImpactParticleSpeedMin),
                            System.Math.Max(settings.ImpactParticleSpeedMin, settings.ImpactParticleSpeedMax));
                        Vector2 velocity = new Vector2(1f, 1f).SafeNormalize(Vector2.UnitX).RotatedByRandom(100) * speed * hitboxScale;
                        int life = Main.rand.Next(System.Math.Max(1, settings.ImpactParticleLifetimeMin),
                            System.Math.Max(settings.ImpactParticleLifetimeMin, settings.ImpactParticleLifetimeMax) + 1);
                        global::CAmod.Particles.UnlimitedMaskSystem.Create(new global::CAmod.Internal.ParticleLibrary.Core.V3.Particles.ParticleInfo(
                            position: origin.ToNumerics(), velocity: velocity.ToNumerics(), rotation: 0f,
                            scale: new System.Numerics.Vector2(System.Math.Max(0f, settings.ImpactParticleDiameter) * hitboxScale),
                            depth: 1f, color: Color.White, duration: life));
                    }
                }
            }
            Projectile.Kill();
        }
    }
}