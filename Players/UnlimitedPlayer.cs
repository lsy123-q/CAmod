using Terraria.Audio;
using ReLogic.Utilities;
using CalamityMod.CalPlayer;
using System;
using System.IO;
using CalamityMod;
using CalamityMod.Buffs.StatBuffs;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.GameInput;

namespace CAmod.Players
{
    public sealed class UnlimitedPlayer : ModPlayer
    {
        public const byte StatePacket = 30;
        public const int ChargeDuration = 1800;
        public const int GrowthPauseDuration = 300;
        public const float BonusPerTick = .02857f / 60f;
        public int ActivationParticlesPerSegment = 96;
        public Microsoft.Xna.Framework.Vector2 ActivationPointA = new(0f, -120f);
        public Microsoft.Xna.Framework.Vector2 ActivationPointB = new(-48f, 24f);
        public Microsoft.Xna.Framework.Vector2 ActivationPointC = new(48f, -24f);
        public Microsoft.Xna.Framework.Vector2 ActivationPointD = new(0f, 120f);
        public float ActivationShapeScale = 1f;
        public float ActivationOffsetX = 0f, ActivationOffsetY = 0f;
        public float ActivationSizeMin = 20f, ActivationSizeMax = 30f;
        public int ActivationLifetimeMin = 35, ActivationLifetimeMax = 55;
        public float ActivationSpeedMin = 1f, ActivationSpeedMax = 1.7f;
        public float ActivationFastChance = .25f, ActivationFastMultiplier = 4f;
        public float ActivationVelocityDecay = .9f, ActivationScaleDecay = .94f;
        // Active-mode player afterimages. Distances in px; speed in px/tick; scales are ratios.
        public bool sssTrailEnabled = true;
        public int sssTrailCount = 6;
        public Microsoft.Xna.Framework.Color sssTrailColorNear = new(60, 150, 255);
        public Microsoft.Xna.Framework.Color sssTrailColorFar = new(160, 70, 255);
        public float sssTrailColorPower = 1f;
        public float sssTrailStartDistance = 4f, sssTrailLength = 48f;
        public float sssTrailScaleNear = 1f, sssTrailScaleFar = .6f, sssTrailScalePower = 1f;
        public float sssTrailOpacityNear = .18f, sssTrailOpacityFar = .03f, sssTrailFadePower = 1f;
        public bool sssTrailFadeWithSpeed = true, sssTrailLengthWithSpeed = true;
        public float sssTrailMinSpeed = .1f, sssTrailSpeedReference = 8f, sssTrailSpeedPower = 5f / 3f;
        public float sssTrailOffsetX = 0f, sssTrailOffsetY = 0f;
        public float sssTrailTeleportCutoff = 256f;
        public bool sssTrailPreserveDyeShaders = false;

        public Microsoft.Xna.Framework.Color ActiveLightColor = new(135, 206, 250);
        public float ActiveLightBrightnessMin = .2f;
        public float ActiveLightBrightnessMax = 1.2f;

        private float chargeCredit;
        private bool shieldHandled, fullChargeNotified;
        private SlotId activationSound = SlotId.Invalid;
        // Impact appearance; diameter is in world pixels, lifetime is in ticks.
        // Follow-up damage digits: scale multiplier, lifetime/fade in ticks, speed in px/tick.
        public float DamageTextScale = .8f;
        public int DamageTextLifetime = 60;
        public float DamageTextSpeedY = -7f;
        public float DamageTextSpeedXMin = 0f, DamageTextSpeedXMax = 0f;
        public float ImpactReferenceWidth = 55f; // Baseline hitbox:55x75; scale by width only.
        public float ImpactHitboxGrowth = .1f;
        public float ImpactHitboxScaleMax = 97f / 55f;
        public int ImpactParticleCount = 35;
        public float ImpactParticleDiameter = 12f;
        public float ImpactParticleSpeedMin = 2f;
        public float ImpactParticleSpeedMax = 2f;
        // Fixed lifetime selected in the player editor.
        public int ImpactParticleLifetimeMin = 25;
        public int ImpactParticleLifetimeMax = 25;
        public Microsoft.Xna.Framework.Color ImpactLayerColor = new Microsoft.Xna.Framework.Color(123, 162, 198);
        public Microsoft.Xna.Framework.Color ImpactEdgeColor = new Microsoft.Xna.Framework.Color(58, 35, 154);
        public float ImpactLayerSpeed = 45f;
        // Spiral settings: rates per tick, lifetime in ticks, distances in pixels.
        public Microsoft.Xna.Framework.Color SpiralEdgeColor = new Microsoft.Xna.Framework.Color(90, 51, 172);
        public float SpiralRateMin = 1f;
        public float SpiralRateMax = 12f;
        public float SpiralSizeMin = 6f;
        public float SpiralSizeMax = 12f;
        public int SpiralLifetimeMin = 20;
        public int SpiralLifetimeMax = 30;
        public int SpiralLifetimeGrowthBonus = 10;
        public float SpiralSpeedMin = .8f;
        public float SpiralSpeedMax = 1.8f;
        public float SpiralSpawnWidth = .5f;
        public float SpiralSpawnHeight = 0f;
        public float SpiralFacingOffset = 0f;
        public float SpiralOriginOffsetX = 0f;
        public float SpiralOriginOffsetY = 20f;
        public float SpiralRadiusMin = 1f;
        public float SpiralRadiusMultiplier = 2f;
        public float SpiralTurns = 2f;
        public float SpiralAngularMultiplier = .6f;
        public float SpiralRadialGrowth = .18f;
        public float SpiralRiseSpeed = 2f;
        public float SpiralEasePower = 3f;
        public float SpiralStretch = .25f;
        public float SpiralFadeInFraction = .1f;
        public float SpiralEndScale = .5f;
        public float SpiralInterpolationStep = 5f;
        public int SpiralInterpolationLimit = 100;
        public float SpiralFrontChance = .25f;
        public float SpiralFrontOpacity = .35f;
        private Microsoft.Xna.Framework.Vector2? previousSpiralPosition;
        private float previousSpiralAngle, previousSpiralSpeed;
        private float spiralCredit;
        public bool Equipped;
        private bool wasEquipped, activationRequested;
        public int ChargeTicks, ActiveTicks, GrowthTicks, GrowthPauseTicks;
        private int chargePause, syncTimer;
        private int pendingTarget = -1, pendingDamage;
        private static bool NamelessSuppressed => global::CAmod.Systems.UnlimitedNamelessCompatibilitySystem.IsSuppressed;
        public bool Active => Equipped && ActiveTicks > 0 && !NamelessSuppressed;
        public float GrowthSpeedMultiplier => 1.10f + .05f * BoostCount;
        public float ExtraDamage => Active ? GrowthTicks * BonusPerTick * GrowthSpeedMultiplier : 0f;
        public float ProcDamageMultiplier => Math.Max(1f, ExtraDamage);
        public float ProcChance => Math.Clamp(ExtraDamage, 0f, 1f);
        internal static bool RollProc(float chance, float roll) => roll < Math.Clamp(chance, 0f, 1f);
        public int BoostCount => (Player.Calamity().adrenalineBoostOne ? 1 : 0)
            + (Player.Calamity().adrenalineBoostTwo ? 1 : 0)
            + (Player.Calamity().adrenalineBoostThree ? 1 : 0);
        public int MaximumDuration => 1800 + 300 * BoostCount;
        public float ShakeScale => .25f + Math.Clamp(GrowthTicks / (float)MaximumDuration, 0f, 1f);
        public float Gauge => NamelessSuppressed ? 0f : Active ? ActiveTicks / (float)MaximumDuration : ChargeTicks / (float)ChargeDuration;

        public override void ResetEffects() { wasEquipped = Equipped; Equipped = false; }
        public override void ProcessTriggers(TriggersSet triggersSet)
        {
            if (!NamelessSuppressed && (Equipped || wasEquipped) && CalamityKeybinds.AdrenalineHotKey.JustPressed)
                activationRequested = true;
        }

        private void DisableNativeAdrenaline()
        {
            var cal = Player.Calamity();
            cal.externalAdrenalineEnabled = false;
            cal.adrenaline = 0f;
            cal.adrenalineModeActive = false;
            Player.ClearBuff(ModContent.BuffType<AdrenalineMode>());
        }

        public override void PostUpdateEquips()
        {
            if (Equipped && Player.Calamity().draedonsHeart) Equipped = false;
            if (!Equipped) return;
            DisableNativeAdrenaline();
            SuppressForNameless();
            Player.statManaMax2 += 50;
            Player.GetDamage(DamageClass.Magic) += .15f;
            Player.GetCritChance(DamageClass.Magic) += 5f;
            Player.manaCost -= .1f;
            if (Active) Player.manaCost = 0f;
        }

        public override void ModifyManaCost(Item item, ref float reduce, ref float mult)
        {
            if (Active) mult = 0f;
        }

        public override void PostUpdate()
        {
            if (Equipped) DisableNativeAdrenaline();
            if (Equipped && SuppressForNameless()) return;
            if (Active && !Main.dedServ && Player.active && !Player.dead)
            {
                EmitActiveSpiral();
                float progress = Math.Clamp(GrowthTicks / (float)MaximumDuration, 0f, 1f);
                float minimum = float.IsFinite(ActiveLightBrightnessMin) ? Math.Clamp(ActiveLightBrightnessMin, 0f, 5f) : .2f;
                float maximum = float.IsFinite(ActiveLightBrightnessMax) ? Math.Clamp(ActiveLightBrightnessMax, minimum, 5f) : Math.Max(minimum, 1.2f);
                float brightness = Microsoft.Xna.Framework.MathHelper.Lerp(minimum, maximum, progress);
                Lighting.AddLight(Player.Center, ActiveLightColor.ToVector3() * brightness);
            }
            else { spiralCredit = 0f; previousSpiralPosition = null; }
            if (Player.whoAmI != Main.myPlayer && Main.netMode != NetmodeID.SinglePlayer) return;
            if (!Equipped || Player.dead)
            {
                bool changed = ChargeTicks != 0 || ActiveTicks != 0 || wasEquipped;
                ResetState();
                if (changed) SendState();
                return;
            }
            if (ActiveTicks > 0)
            {
                ActiveTicks--;
                if (GrowthPauseTicks > 0) GrowthPauseTicks--;
                else GrowthTicks++;
                Player.statMana = Player.statManaMax2;
                if (ActiveTicks == 0) { GrowthTicks = 0; ChargeTicks = 0; }
            }
            else
            {
                if (GrowthPauseTicks > 0) GrowthPauseTicks--;
                if (chargePause > 0) chargePause--;
                else if (CalamityPlayer.areThereAnyDamnBosses && Player.Calamity().adrenalinePauseTimer <= 0)
                {
                    var cal = Player.Calamity();
                    chargeCredit += ChargeDuration / (float)Math.Max(1, cal.AdrenalineChargeTime) * (cal.stressPills ? 1.2f : 1f);
                    int gain = (int)MathF.Floor(chargeCredit + .0001f);
                    chargeCredit -= gain;
                    ChargeTicks = Math.Min(ChargeDuration, ChargeTicks + gain);
                }
                else if (!CalamityPlayer.areThereAnyDamnBosses && !global::CalamityMod.Events.BossRushEvent.BossRushActive) ChargeTicks = Math.Max(0, ChargeTicks - 10);
                if (ChargeTicks >= ChargeDuration && !fullChargeNotified)
                {
                    fullChargeNotified = true;
                    if (!Main.dedServ) SoundEngine.PlaySound(CalamityPlayer.AdrenalineFilledSound);
                }
                if (ChargeTicks < ChargeDuration) fullChargeNotified = false;
                if (activationRequested && ChargeTicks >= ChargeDuration)
                {
                    ActiveTicks = MaximumDuration;
                    StartActivationSound();
                    ChargeTicks = GrowthTicks = 0;
                    Player.statMana = Player.statManaMax2;
                }
            }
            activationRequested = false;
            if (++syncTimer >= 15) SendState();
        }

        private bool SuppressForNameless()
        {
            if (!NamelessSuppressed) return false;
            bool changed = ChargeTicks != 0 || ActiveTicks != 0 || GrowthTicks != 0
                || GrowthPauseTicks != 0 || chargePause != 0 || activationRequested || chargeCredit != 0f
                || pendingTarget >= 0 || pendingDamage != 0;
            // Retain passive equipped stats; erase only the replaceable Adrenaline ability.
            ResetState();
            if (changed && Player.whoAmI == Main.myPlayer) SendState();
            return true;
        }

        private void EmitActiveSpiral()
        {
            if (global::CAmod.Particles.UnlimitedMaskSystem.Buffer == null) return;
            float growth = Math.Clamp(GrowthTicks / (float)MaximumDuration, 0f, 1f);
            spiralCredit += Math.Clamp(Microsoft.Xna.Framework.MathHelper.Lerp(SpiralRateMin, SpiralRateMax, growth), 0f, 200f);
            int count = (int)spiralCredit;
            spiralCredit -= count;
            float width = Math.Max(0f, SpiralSpawnWidth) * Player.width;
            float height = Math.Max(0f, SpiralSpawnHeight) * Player.height;
            var endpoint = new Microsoft.Xna.Framework.Vector2(
                Main.rand.NextFloat(-width, width), Main.rand.NextFloat(-height, height))
                + new Microsoft.Xna.Framework.Vector2(-Player.direction * SpiralFacingOffset, 0f);
            float angle = Main.rand.NextFloat(Microsoft.Xna.Framework.MathHelper.TwoPi);
            float speed = Main.rand.NextFloat(Math.Max(0f, SpiralSpeedMin), Math.Max(Math.Max(0f, SpiralSpeedMin), SpiralSpeedMax));
            var start = previousSpiralPosition ?? endpoint;
            float startAngle = previousSpiralPosition.HasValue ? previousSpiralAngle : angle;
            float startSpeed = previousSpiralPosition.HasValue ? previousSpiralSpeed : speed;
            if (count > 0)
            {
                int steps = (int)Math.Ceiling(Microsoft.Xna.Framework.Vector2.Distance(start, endpoint) / Math.Max(.5f, SpiralInterpolationStep));
                count = Math.Clamp(Math.Max(count, steps), 1, Math.Clamp(SpiralInterpolationLimit, 1, 1000));
                float delta = Microsoft.Xna.Framework.MathHelper.WrapAngle(angle - startAngle);
                for (int i = 1; i <= count; i++)
                {
                    float t = i / (float)count;
                    var position = Microsoft.Xna.Framework.Vector2.Lerp(start, endpoint, t);
                    float radian = startAngle + delta * t;
                    float interpolatedSpeed = Microsoft.Xna.Framework.MathHelper.Lerp(startSpeed, speed, t);
                    var velocity = new Microsoft.Xna.Framework.Vector2(MathF.Cos(radian), MathF.Sin(radian)) * interpolatedSpeed;
                    float size = Main.rand.NextFloat(Math.Max(0f, SpiralSizeMin), Math.Max(Math.Max(0f, SpiralSizeMin), SpiralSizeMax));
                    int life = Main.rand.Next(Math.Max(1, SpiralLifetimeMin), Math.Max(Math.Max(1, SpiralLifetimeMin), SpiralLifetimeMax) + 1);
                    life += (int)MathF.Round(Math.Max(0, SpiralLifetimeGrowthBonus) * growth);
                    bool front = Main.rand.NextFloat() < Math.Clamp(SpiralFrontChance, 0f, 1f);
                    global::CAmod.Particles.UnlimitedMaskSystem.Create(new global::CAmod.Internal.ParticleLibrary.Core.V3.Particles.ParticleInfo(
                        new System.Numerics.Vector2(position.X + Player.Center.X + SpiralOriginOffsetX, position.Y + Player.Center.Y + SpiralOriginOffsetY), new System.Numerics.Vector2(velocity.X, velocity.Y),
                        radian, new System.Numerics.Vector2(size * Microsoft.Xna.Framework.MathHelper.Lerp(.5f, 1f, growth)), Microsoft.Xna.Framework.Color.White,
                        life, 0f, 0f, 0f, 0f, Player.direction, Player.whoAmI, 0f, 0f), front);
                }
                previousSpiralPosition = endpoint; previousSpiralAngle = angle; previousSpiralSpeed = speed;
            }
        }
        public override void ModifyHitByNPC(NPC npc, ref Player.HurtModifiers modifiers)
            => ApplyFullChargeProtection(ref modifiers);

        public override void ModifyHitByProjectile(Projectile projectile, ref Player.HurtModifiers modifiers)
            => ApplyFullChargeProtection(ref modifiers);

        private void ApplyFullChargeProtection(ref Player.HurtModifiers modifiers)
        {
            if (!Equipped || NamelessSuppressed || Active || ChargeTicks < ChargeDuration) return;
            var cal = Player.Calamity();
            // Match native full-Adrenaline DR and its pre-defense multiplier channel.
            // Existing energy shields and Lumen's ready/active shield take precedence.
            if (cal.draedonsHeart || cal.TotalEnergyShielding > 0 ||
                Player.GetModPlayer<LumenAegisPlayer>().HasReadyOrActiveShield) return;
            modifiers.IncomingDamageMultiplier *= 1f - cal.GetAdrenalineDR();
        }
        public override void ModifyHurt(ref Player.HurtModifiers modifiers)
        {
            shieldHandled = false;
            if (!Equipped) return;
            var cal = Player.Calamity();
            int shields = cal.SpongeShieldDurability + cal.RoverDriveShieldDurability + cal.LunicCorpsShieldDurability + cal.pSoulShieldDurability;
            modifiers.ModifyHurtInfo += (ref Player.HurtInfo info) =>
            {
                int after = cal.SpongeShieldDurability + cal.RoverDriveShieldDurability + cal.LunicCorpsShieldDurability + cal.pSoulShieldDurability;
                if (shields > after) NotifyShieldHit();
            };
        }
        internal void NotifyShieldHit()
        {
            if (!Equipped || shieldHandled || Player.whoAmI != Main.myPlayer) return;
            shieldHandled = true;
            if (!Active)
            {
                ChargeTicks /= 2; chargeCredit = 0f; chargePause = 60; fullChargeNotified = false;
            }
            SendState();
        }
        internal void NotifyEvolutionDodge()
        {
            if (!Equipped || Player.whoAmI != Main.myPlayer) return;
            if (Active) GrowthPauseTicks = GrowthPauseDuration;
            else { ChargeTicks = 0; chargeCredit = 0f; chargePause = 60; fullChargeNotified = false; }
            shieldHandled = true;
            SendState();
        }
        private void EmitActivationBurst()
        {
            if (Main.dedServ) return;
            int count = Math.Clamp(ActivationParticlesPerSegment, 0, 2000);
            var points = new[] { ActivationPointA, ActivationPointB, ActivationPointC, ActivationPointD };
            var origin = Player.Center + new Microsoft.Xna.Framework.Vector2(ActivationOffsetX, ActivationOffsetY);
            for (int i = 0; i < count; i++)
            {
                float speed = Main.rand.NextFloat(Math.Max(0f, ActivationSpeedMin), Math.Max(Math.Max(0f, ActivationSpeedMin), ActivationSpeedMax));
                if (Main.rand.NextFloat() < Math.Clamp(ActivationFastChance, 0f, 1f)) speed *= Math.Max(0f, ActivationFastMultiplier);
                for (int segment = 0; segment < 3; segment++)
                {
                    var position = origin + Microsoft.Xna.Framework.Vector2.Lerp(points[segment], points[segment + 1], (i + .5f) / count) * ActivationShapeScale;
                    var velocity = Main.rand.NextVector2Unit() * speed;
                    float size = Main.rand.NextFloat(Math.Max(0f, ActivationSizeMin), Math.Max(Math.Max(0f, ActivationSizeMin), ActivationSizeMax));
                    int life = Main.rand.Next(Math.Max(1, ActivationLifetimeMin), Math.Max(Math.Max(1, ActivationLifetimeMin), ActivationLifetimeMax) + 1);
                    global::CAmod.Particles.UnlimitedMaskSystem.Create(new global::CAmod.Internal.ParticleLibrary.Core.V3.Particles.ParticleInfo(
                        new System.Numerics.Vector2(position.X, position.Y), new System.Numerics.Vector2(velocity.X, velocity.Y),
                        0f, new System.Numerics.Vector2(size), Microsoft.Xna.Framework.Color.White, life,
                        Math.Clamp(ActivationVelocityDecay, 0f, 1f), Math.Clamp(ActivationScaleDecay, 0f, 1f)));
                }
            }
        }
        public override void OnHurt(Player.HurtInfo info)
        {
            if (!Equipped || info.Damage <= 0) return;
            GrowthPauseTicks = GrowthPauseDuration;
            if (!Active && !shieldHandled)
            {
                if (ChargeTicks >= ChargeDuration && !Main.dedServ && Player.whoAmI == Main.myPlayer)
                    SoundEngine.PlaySound(Main.zenithWorld ? CalamityPlayer.AdrenalineHurtGFB : CalamityPlayer.AdrenalineHurtSound, Player.Center);
                ChargeTicks = 0;
                chargeCredit = 0f;
                chargePause = global::CAmod.Systems.LumenAegisCalamitySystem.AdrenalinePauseAfterHit;
                fullChargeNotified = false;
            }
            if (Player.whoAmI == Main.myPlayer) SendState();
        }

        public override void UpdateDead() => ResetState();
        private void ResetState()
        {
            StopActivationSound();
            spiralCredit = chargeCredit = 0f; previousSpiralPosition = null;
            shieldHandled = fullChargeNotified = false;
            ChargeTicks = ActiveTicks = GrowthTicks = GrowthPauseTicks = chargePause = 0;
            activationRequested = false;
            pendingTarget = -1; pendingDamage = 0;
        }

        public override void ModifyHitNPCWithItem(Item item, NPC target, ref NPC.HitModifiers modifiers)
            => PrepareBonus(target, item.DamageType);
        public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
        {
            if (proj.type == ModContent.ProjectileType<global::CAmod.Projectiles.UnlimitedBonusHit>()
                || proj.type == ModContent.ProjectileType<global::CAmod.Projectiles.BrimstoneFlower>()
                || proj.type == ModContent.ProjectileType<global::CAmod.Projectiles.HolyScorchAsteroid>()
                || proj.type == ModContent.ProjectileType<global::CAmod.Projectiles.GodSlayerScorchSlash>() || proj.type==ModContent.ProjectileType<global::CAmod.Projectiles.DragonFireScorchClaw>())
            {
                pendingTarget = -1; pendingDamage = 0;
                return;
            }
            PrepareBonus(target, proj.DamageType);
        }
        private void PrepareBonus(NPC target, DamageClass damageClass)
        {
            pendingTarget = -1; pendingDamage = 0;
            if (Active && ExtraDamage > 0f && damageClass.CountsAsClass(DamageClass.Magic)
                && Player.whoAmI == Main.myPlayer && RollProc(ProcChance, Main.rand.NextFloat()))
                global::CAmod.Systems.UnlimitedSystem.PrepareHit(Player.whoAmI, target.whoAmI);
        }
        internal void StoreBonus(int target, int damage) { pendingTarget = target; pendingDamage = damage; }
        public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone) => DeliverBonus(target);
        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone) => DeliverBonus(target);
        private void DeliverBonus(NPC target)
        {
            int damage = pendingTarget == target.whoAmI ? pendingDamage : 0;
            pendingTarget = -1; pendingDamage = 0;
            if (!Active || damage <= 0 || !target.active || target.life <= 0 || target.dontTakeDamage) return;
            global::CAmod.Systems.BonusHitEffects.PlayBonusHitSound(target.Center);
            Projectile.NewProjectile(Player.GetSource_OnHit(target), target.Center, Microsoft.Xna.Framework.Vector2.Zero,
                ModContent.ProjectileType<global::CAmod.Projectiles.UnlimitedBonusHit>(), damage, 0f, Player.whoAmI, target.whoAmI);
        }

        internal static float ActivationVolumeAtTick(int age) =>
            age < 120 ? 1f : Math.Clamp((180 - age) / 60f, 0f, 1f);

        private void StartActivationSound()
        {
            if (Main.dedServ || Player.whoAmI != Main.myPlayer) return;
            StopActivationSound();
            EmitActivationBurst();
            long started = System.Diagnostics.Stopwatch.GetTimestamp();
            activationSound = SoundEngine.PlaySound(CalamityPlayer.AdrenalineActivationSound, Player.Center,
                sound =>
                {
                    int age = (int)((System.Diagnostics.Stopwatch.GetTimestamp() - started) * 60d / System.Diagnostics.Stopwatch.Frequency);
                    sound.Volume = ActivationVolumeAtTick(age);
                    return age < 180 && Active && !Player.dead && !Main.gameMenu;
                });
        }

        private void StopActivationSound()
        {
            if (!Main.dedServ && SoundEngine.TryGetActiveSound(activationSound, out var sound))
                sound.Stop();
            activationSound = SlotId.Invalid;
        }
        public override void SyncPlayer(int toWho, int fromWho, bool newPlayer) => SendState(toWho, fromWho);
        private void SendState(int toWho = -1, int fromWho = -1)
        {
            syncTimer = 0;
            if (Main.netMode == NetmodeID.SinglePlayer) return;
            var packet = Mod.GetPacket();
            packet.Write(StatePacket); packet.Write((byte)Player.whoAmI);
            packet.Write(ChargeTicks); packet.Write(ActiveTicks); packet.Write(GrowthTicks); packet.Write(GrowthPauseTicks);
            packet.Send(toWho, fromWho);
        }
        internal static void Receive(BinaryReader reader, int sender)
        {
            int index = reader.ReadByte();
            int charge = reader.ReadInt32(), active = reader.ReadInt32(), growth = reader.ReadInt32(), pause = reader.ReadInt32();
            if (index >= Main.maxPlayers || Main.netMode == NetmodeID.Server && index != sender) return;
            var state = Main.player[index].GetModPlayer<UnlimitedPlayer>();
            if (NamelessSuppressed)
            {
                state.ResetState();
                if (Main.netMode == NetmodeID.Server) state.SendState(-1, sender);
                return;
            }
            state.ChargeTicks = Math.Clamp(charge, 0, ChargeDuration);
            bool activationStarted = state.ActiveTicks <= 0 && active > 0;
            state.ActiveTicks = Math.Clamp(active, 0, 5400);
            state.GrowthTicks = Math.Clamp(growth, 0, 5400);
            state.GrowthPauseTicks = Math.Clamp(pause, 0, GrowthPauseDuration);
            if (activationStarted && Main.netMode != NetmodeID.Server && index != Main.myPlayer) state.EmitActivationBurst();
            if (Main.netMode == NetmodeID.Server) state.SendState(-1, sender);
        }
    }
}
