using ParticleLibrary.Utilities;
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
        public override bool PreDraw(ref Color lightColor) => false;
        public override void AI()
        {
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
                        global::CAmod.Players.GlassCannonPlayer.PlayBonusHitSound(target.Center);
                    CombatText.NewText(target.getRect(), Color.White, hit.Damage);
                    var settings = Main.player[Projectile.owner].GetModPlayer<global::CAmod.Players.UnlimitedPlayer>();
                    Vector2 origin = target.position + new Vector2(Main.rand.NextFloat(target.width), Main.rand.NextFloat(target.height));
                    int count = System.Math.Clamp(settings.ImpactParticleCount, 0, 20000);
                    for (int i = 0; i < count; i++)
                    {
                        float speed = Main.rand.NextFloat(System.Math.Max(0f, settings.ImpactParticleSpeedMin),
                            System.Math.Max(settings.ImpactParticleSpeedMin, settings.ImpactParticleSpeedMax));
                        Vector2 velocity = new Vector2(1f, 1f).SafeNormalize(Vector2.UnitX).RotatedByRandom(100) * speed;
                        int life = Main.rand.Next(System.Math.Max(1, settings.ImpactParticleLifetimeMin),
                            System.Math.Max(settings.ImpactParticleLifetimeMin, settings.ImpactParticleLifetimeMax) + 1);
                        global::CAmod.Particles.UnlimitedMaskSystem.Create(new ParticleLibrary.Core.V3.Particles.ParticleInfo(
                            position: origin.ToNumerics(), velocity: velocity.ToNumerics(), rotation: 0f,
                            scale: new System.Numerics.Vector2(System.Math.Max(0f, settings.ImpactParticleDiameter)),
                            depth: 1f, color: Color.White, duration: life));
                    }
                }
            }
            Projectile.Kill();
        }
    }
}