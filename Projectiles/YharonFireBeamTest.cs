using CAmod.Systems;
using CAmod.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using Terraria.DataStructures;
using Terraria.ID;

namespace CAmod.Projectiles;

// Visual test projectile: spawn velocity supplies direction, not movement.
public sealed class YharonFireBeamTest : ModProjectile
{
    public float Age;
    public float EvolutionTime;
    public YharonFireBeamPlayer Settings => (Projectile.owner >= 0 && Projectile.owner < Main.maxPlayers
        ? Main.player[Projectile.owner] : Main.LocalPlayer).GetModPlayer<YharonFireBeamPlayer>();
    public override void OnSpawn(IEntitySource source)
    {
        Projectile.timeLeft = System.Math.Clamp(Settings.YharonFireBeamLifetimeTicks, 1, 36000);
        if (Main.netMode == NetmodeID.SinglePlayer || Projectile.owner == Main.myPlayer
            || (Main.netMode == NetmodeID.Server && Projectile.owner == 255))
        {
            Projectile.ai[2] = Main.rand.NextFloat() < MathHelper.Clamp(Settings.YharonFireBeamVerticalFlipChance, 0, 1) ? -1f : 1f;
            Projectile.netUpdate = true;
        }
    }
    public static float Fade(float age, float start, float duration, float power) =>
        1f - (float)System.Math.Pow(MathHelper.Clamp((age - start) / System.Math.Max(duration, .001f), 0, 1), System.Math.Max(power, .001f));
    public override string Texture => "Terraria/Images/Projectile_0";
    public override void SetStaticDefaults() => Terraria.ID.ProjectileID.Sets.DrawScreenCheckFluff[Type] = 2000;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 8;
        Projectile.timeLeft = 30;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Magic;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
    }
    public override bool ShouldUpdatePosition() => false;
    public override void AI()
    {
        var s = Settings;
        EvolutionTime += s.YharonFireBeamNoiseEvolution * Fade(Age, s.YharonFireBeamEvolutionFadeStartTicks,
            s.YharonFireBeamEvolutionFadeDurationTicks, s.YharonFireBeamFadePower) / 60f;
        Age++;
        if (Projectile.velocity.LengthSquared() > .0001f)
            Projectile.rotation = Projectile.velocity.ToRotation();
        global::CAmod.Particles.YharonBeamStarSystem.Emit(this);
        global::CAmod.Particles.YharonBeamStarSystem.EmitMuzzle(this);
    }
    public override bool PreDraw(ref Color lightColor)
        => false;

    // Called by the system in remaining-life order, inside a shared AlphaBlend batch.
    internal void DrawVisuals(bool additivePass)
    {
        Texture2D texture = YharonFireBeamSystem.GetImage(Projectile);
        if (texture == null) return;
        Player owner = Projectile.owner >= 0 && Projectile.owner < Main.maxPlayers
            && Main.player[Projectile.owner].active ? Main.player[Projectile.owner] : Main.LocalPlayer;
        var settings = owner.GetModPlayer<YharonFireBeamPlayer>();
        float alpha = Strength(settings.YharonFireBeamAlphaBrightness);
        float additive = Strength(settings.YharonFireBeamAdditiveBrightness);
        float yScale = float.IsFinite(settings.YharonFireBeamRenderTargetYScale)
            ? MathHelper.Max(0f, settings.YharonFireBeamRenderTargetYScale) : 1f;
        if (!additivePass && alpha > 0) DrawLayer(texture, new Color(alpha, alpha, alpha, 1f), yScale);
        if (additivePass && additive > 0) DrawLayer(texture, new Color(additive, additive, additive, 0f), yScale);
    }
    private static float Strength(float value) => float.IsFinite(value) ? MathHelper.Clamp(value, 0, 1) : 0;
    private void DrawLayer(Texture2D texture, Color color, float yScale) =>
        Main.spriteBatch.Draw(texture, Projectile.Center - Main.screenPosition, null,
            color, Projectile.rotation, new Vector2(0, texture.Height * .5f),
            new Vector2(Settings.YharonFireBeamLength / texture.Width, Settings.YharonFireBeamHeight * yScale / texture.Height) * Projectile.scale,
            Projectile.ai[2] < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None, 0);
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        float collisionPoint = 0;
        Vector2 end = Projectile.Center + Projectile.rotation.ToRotationVector2() * Settings.YharonFireBeamLength * Projectile.scale;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center, end,
            System.Math.Max(0, Settings.YharonFireBeamHitboxHalfWidth) * 2 * Projectile.scale, ref collisionPoint);
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        target.AddBuff(BuffID.Daybreak, 180);
        // Only the first simulation tick produces impact visuals; later hits still deal damage.
        if (Age != 1f) return;
        Vector2 direction = Projectile.rotation.ToRotationVector2();
        Vector2 impact = global::CAmod.Particles.LazharWarbannerHitEffects.ImpactPoint(target.Hitbox, Projectile.Center,
            direction, Settings.YharonFireBeamLength * Projectile.scale, Settings.YharonFireBeamHitboxHalfWidth * Projectile.scale);
        global::CAmod.Particles.LazharWarbannerHitEffects.Emit(target, impact, direction, Settings);
    }
}
