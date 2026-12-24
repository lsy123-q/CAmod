using System;
using CAmod.Items.Weapons;
using CAmod.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CAmod.Projectiles;

public sealed class LazharHoldout : ModProjectile
{
    public override string Texture => "CAmod/Items/Weapons/Lazhar";
    public override void SetStaticDefaults() => ProjectileID.Sets.HeldProjDoesNotUsePlayerGfxOffY[Type] = true;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 2;
        Projectile.hide = true;
        Projectile.netImportant = true;
    }
    public override bool? CanDamage() => false;
    public override bool ShouldUpdatePosition() => false;

    internal static LazharHoldout SpawnIfNeeded(Player player, IEntitySource source, Vector2 aim)
    {
        if (player.whoAmI != Main.myPlayer) return null;
        int type = ModContent.ProjectileType<LazharHoldout>();
        foreach (Projectile p in Main.ActiveProjectiles)
            if (p.owner == player.whoAmI && p.type == type)
            {
                if (aim.LengthSquared() > .0001f && float.IsFinite(aim.X) && float.IsFinite(aim.Y))
                {
                    p.ai[0] = p.rotation = aim.ToRotation();
                    p.netUpdate = true;
                }
                return p.ModProjectile as LazharHoldout;
            }
        if (!float.IsFinite(aim.X) || !float.IsFinite(aim.Y) || aim.LengthSquared() < .0001f)
            aim = new Vector2(player.direction, 0);
        float angle = MathF.Atan2(aim.Y, aim.X);
        int index = Projectile.NewProjectile(source, player.MountedCenter, Vector2.Zero, type, 0, 0, player.whoAmI, angle);
        if (index < 0 || index >= Main.maxProjectiles) return null;
        var holdout = Main.projectile[index].ModProjectile as LazharHoldout;
        if (holdout != null) { holdout.Projectile.rotation = angle;  }
        return holdout;
    }

    internal static Vector2 GripPosition(Player player, float angle)
    {
        var s = player.GetModPlayer<YharonFireBeamPlayer>();
        Vector2 forward = angle.ToRotationVector2();
        Vector2 perpendicular = new Vector2(-forward.Y, forward.X) * player.gravDir;
        return player.RotatedRelativePoint(player.MountedCenter, true)
            + forward * s.LazharWeaponOffsetX + perpendicular * s.LazharWeaponOffsetY;
    }

    public override void AI()
    {
        Player player = Main.player[Projectile.owner];
        if (!player.active || player.dead || player.CCed || player.noItems
            || player.HeldItem.type != ModContent.ItemType<Lazhar>() || player.itemAnimation <= 0)
        { Projectile.Kill(); return; }
        // ai[0] is captured only by each item cast. Never track the mouse between casts.
        Projectile.rotation = Projectile.ai[0];
        Projectile.timeLeft = 2;
        Projectile.direction = Projectile.spriteDirection = PrometheusHoldout.Facing(Projectile.rotation, player.direction);
        player.ChangeDir(Projectile.direction);
        Projectile.Center = GripPosition(player, Projectile.rotation);
        player.heldProj = Projectile.whoAmI;
        player.itemLocation = Projectile.Center;
        player.itemRotation = MathHelper.WrapAngle(Projectile.rotation - (player.direction < 0 ? MathHelper.Pi : 0));
        float armAngle = Projectile.rotation * player.gravDir - MathHelper.PiOver2;
        player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Quarter, armAngle);
        player.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.Full, armAngle + .3f * player.direction * player.gravDir);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Player player = Main.player[Projectile.owner];
        var s = player.GetModPlayer<YharonFireBeamPlayer>();
        Projectile.Center = GripPosition(player, Projectile.rotation);
        Texture2D texture = TextureAssets.Projectile[Type].Value;
        bool flip = (Projectile.spriteDirection < 0) != (player.gravDir < 0);
        Vector2 grip = new(MathHelper.Clamp(s.LazharGripOriginX, 0, 1) * texture.Width,
            MathHelper.Clamp(s.LazharGripOriginY, 0, 1) * texture.Height);
        float diagonal = MathF.Atan2(Math.Max(1, texture.Height - 10), Math.Max(1, texture.Width - 10));
        if (flip) grip.Y = texture.Height - grip.Y;
        Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, null, lightColor,
            Projectile.rotation + (flip ? -diagonal : diagonal), grip,
            player.GetAdjustedItemScale(player.HeldItem) * Math.Max(0, s.LazharWeaponVisualScale),
            flip ? SpriteEffects.FlipVertically : SpriteEffects.None, 0);
        return false;
    }
}
