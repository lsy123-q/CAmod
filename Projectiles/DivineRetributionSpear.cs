using System;

using Terraria.Audio;
using Terraria.ID;
using Terraria;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
namespace CAmod.Projectiles
{
    public class DivineRetributionSpear : ModProjectile
    {
        private Particles.PrometheusRibbon ribbon;
        internal Particles.PrometheusRibbon Ribbon => ribbon ??= new();

        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.TrailCacheLength[Type] = 128;
            ProjectileID.Sets.TrailingMode[Type] = 0;
        }

        public override void SetDefaults()
        {
            Projectile.width = 30;
            Projectile.height = 30;
            Projectile.friendly = true;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = false;
            Projectile.DamageType = DamageClass.Magic;
            // 마법 투사체로 설정한다

            Projectile.extraUpdates = 1;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 420;
        }

        public override void AI()
        {
            float num953 = 25f * Projectile.ai[1];
            // 관성 계수다
            int a = 1;
            float scaleFactor12 = 5f * Projectile.ai[1];
            // 유도 보정 강도다

            float num954 = 1000f;
            // 플레이어와의 최대 거리다

            Color lightColor = Color.Lerp(PrometheusSettings.PrometheusLightColor, PrometheusSettings.PrometheusNightLightColor,
                Systems.PrometheusAppearanceSystem.NightBlend);
            Lighting.AddLight(Projectile.Center, lightColor.ToVector3()
                * Particles.PrometheusMaskSystem.Safe(PrometheusSettings.PrometheusLightIntensity, .7f, 0f, 10f));
            // 발광 효과다

            Player owner = Main.player[Projectile.owner];

            if (owner.active && !owner.dead)
            {
                bool hasTarget = GodKiller.TryHomeInOnNPC(
                    Projectile, true, 200f, 9f, 20f, ref a);
                if (!hasTarget && Projectile.Distance(owner.Center) > num954)
                {
                    Vector2 moveDirection = owner.Center - Projectile.Center;
                    if (moveDirection.LengthSquared() < 0.001f)
                        moveDirection = Vector2.UnitY;
                    else
                        moveDirection.Normalize();
                    Projectile.velocity =
                        (Projectile.velocity * (num953 - 1f) + moveDirection * scaleFactor12) / num953;
                    // 플레이어 쪽으로 복귀시킨다
                    return;
                }

            }
            else
            {
                if (Projectile.timeLeft > 30)
                    Projectile.timeLeft = 30;
                // 주인이 사망했으면 빠르게 소멸시킨다
            }
        }

        public override void PostAI()
        {
            // Homing changes velocity during AI; pose must use that final direction.
            Projectile.spriteDirection = Projectile.velocity.X < 0f ? -1 : 1;
            Vector2 facing = Projectile.velocity * Projectile.spriteDirection;
            if (facing.LengthSquared() > .000001f)
                Projectile.rotation = MathF.Atan2(facing.Y, facing.X);
        }

        internal static Vector2 VisualPivot(Projectile projectile) => projectile.Center;

        public override bool PreDraw(ref Color lightColor)
        {
            return false;
        }

        internal static void DrawBody(SpriteBatch batch, Projectile projectile)
        {
            float night = Systems.PrometheusAppearanceSystem.NightBlend;
            float scale = projectile.scale * Particles.PrometheusMaskSystem.Safe(
                PrometheusSettings.PrometheusProjectileVisualScale, 1, .01f, 10)
                * Particles.PrometheusMaskSystem.ExpireScale(projectile);
            Color color = Color.White * Particles.PrometheusMaskSystem.Safe(PrometheusSettings.PrometheusProjectileOpacity, 1, 0, 1);
            var dayTexture = Terraria.GameContent.TextureAssets.Projectile[projectile.type].Value;
            var nightTexture = Systems.PrometheusAppearanceSystem.NightSpear.Value;
            var flip = projectile.spriteDirection == 1 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
            Vector2 position = VisualPivot(projectile) - Main.screenPosition;
            batch.Draw(dayTexture, position, null, color * (1f - night), projectile.rotation,
                dayTexture.Size() * .5f, scale, flip, 0f);
            batch.Draw(nightTexture, position, null, color * night, projectile.rotation,
                nightTexture.Size() * .5f, scale, flip, 0f);
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            try
            {
                int holy = ModContent.Find<ModBuff>("CalamityMod", "HolyFlames").Type;
                target.AddBuff(holy, 180);
                // HolyFlames 디버프를 3초 부여한다
            }
            catch { }
        }

        public override void Kill(int timeLeft)
        {
            // Capture oldPos before the explosion changes the projectile's hitbox size.
            Particles.PrometheusRibbonSystem.Detach(Projectile);
            Projectile.position = Projectile.Center;
            Projectile.width = Projectile.height = 96;
            Projectile.position -= new Vector2(Projectile.width / 2f, Projectile.height / 2f);
            // 폭발 판정 크기를 확장한다

            Projectile.maxPenetrate = -1;
            Projectile.penetrate = -1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 10;
            // 다단히트 판정을 설정한다

            Projectile.Damage();
            // 폭발 데미지를 준다

            SoundEngine.PlaySound(SoundID.Item74, Projectile.Center);
            // 폭발음을 재생한다

            Particles.PrometheusMaskSystem.EmitExplosion(Projectile);
        }



    }
}
