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
        public const int GrowthPauseDuration = 600;
        public const float BonusPerTick = (9f / 14f) / 3600f;
        private SlotId activationSound = SlotId.Invalid;
        // Impact appearance; diameter is in world pixels, lifetime is in ticks.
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
        public int SpiralLifetimeMin = 15;
        public int SpiralLifetimeMax = 25;
        public float SpiralSpeedMin = .8f;
        public float SpiralSpeedMax = 1.8f;
        public float SpiralSpawnWidth = .5f;
        public float SpiralSpawnHeight = .5f;
        public float SpiralFacingOffset = 2f;
        public float SpiralOriginOffsetX = 0f;
        public float SpiralOriginOffsetY = 10f;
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
        public float SpiralFrontOpacity = .5f;
        private Microsoft.Xna.Framework.Vector2? previousSpiralPosition;
        private float previousSpiralAngle, previousSpiralSpeed;
        private float spiralCredit;
        public bool Equipped;
        private bool wasEquipped, activationRequested;
        public int ChargeTicks, ActiveTicks, GrowthTicks, GrowthPauseTicks;
        private int chargePause, syncTimer;
        private int pendingTarget = -1, pendingDamage;
        public bool Active => Equipped && ActiveTicks > 0;
        public float GrowthSpeedMultiplier => 1f + .15f * BoostCount;
        public float ExtraDamage => Active ? GrowthTicks * BonusPerTick * GrowthSpeedMultiplier : 0f;
        public float ProcDamageMultiplier => Math.Max(1f, ExtraDamage);
        public float ProcChance => Math.Clamp(ExtraDamage, 0f, 1f);
        internal static bool RollProc(float chance, float roll) => roll < Math.Clamp(chance, 0f, 1f);
        public int BoostCount => (Player.Calamity().adrenalineBoostOne ? 1 : 0)
            + (Player.Calamity().adrenalineBoostTwo ? 1 : 0)
            + (Player.Calamity().adrenalineBoostThree ? 1 : 0);
        public int MaximumDuration => 3600 + 600 * BoostCount;
        public float ShakeScale => .25f + Math.Clamp(GrowthTicks / (float)MaximumDuration, 0f, 1f);
        public float Gauge => Active ? ActiveTicks / (float)MaximumDuration : ChargeTicks / (float)ChargeDuration;

        public override void ResetEffects() { wasEquipped = Equipped; Equipped = false; }
        public override void ProcessTriggers(TriggersSet triggersSet)
        {
            if ((Equipped || wasEquipped) && CalamityKeybinds.AdrenalineHotKey.JustPressed)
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
            Player.statManaMax2 += 50;
            Player.GetDamage(DamageClass.Magic) += .15f;
            Player.GetCritChance(DamageClass.Magic) += 5f;
            if (Active) Player.manaCost = 0f;
        }

        public override void ModifyManaCost(Item item, ref float reduce, ref float mult)
        {
            if (Active) mult = 0f;
        }

        public override void PostUpdate()
        {
            if (Equipped) DisableNativeAdrenaline();
            if (Active && !Main.dedServ && Player.active && !Player.dead) EmitActiveSpiral();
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
                else if (CalamityPlayer.areThereAnyDamnBosses)
                    ChargeTicks = Math.Min(ChargeDuration, ChargeTicks + 1);
                else ChargeTicks = Math.Max(0, ChargeTicks - 10);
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
                    bool front = Main.rand.NextFloat() < Math.Clamp(SpiralFrontChance, 0f, 1f);
                    global::CAmod.Particles.UnlimitedMaskSystem.Create(new ParticleLibrary.Core.V3.Particles.ParticleInfo(
                        new System.Numerics.Vector2(position.X + Player.Center.X + SpiralOriginOffsetX, position.Y + Player.Center.Y + SpiralOriginOffsetY), new System.Numerics.Vector2(velocity.X, velocity.Y),
                        radian, new System.Numerics.Vector2(size * Microsoft.Xna.Framework.MathHelper.Lerp(.5f, 1f, growth)), Microsoft.Xna.Framework.Color.White,
                        life, 0f, 0f, 0f, 0f, Player.direction, Player.whoAmI, 0f, 0f), front);
                }
                previousSpiralPosition = endpoint; previousSpiralAngle = angle; previousSpiralSpeed = speed;
            }
        }
        public override void OnHurt(Player.HurtInfo info)
        {
            if (!Equipped || info.Damage <= 0) return;
            GrowthPauseTicks = GrowthPauseDuration;
            if (!Active) { ChargeTicks = 0; chargePause = 60; }
            if (Player.whoAmI == Main.myPlayer) SendState();
        }

        public override void UpdateDead() => ResetState();
        private void ResetState()
        {
            StopActivationSound();
            spiralCredit = 0f; previousSpiralPosition = null;
            ChargeTicks = ActiveTicks = GrowthTicks = GrowthPauseTicks = chargePause = 0;
            activationRequested = false;
            pendingTarget = -1; pendingDamage = 0;
        }

        public override void ModifyHitNPCWithItem(Item item, NPC target, ref NPC.HitModifiers modifiers)
            => PrepareBonus(target, item.DamageType);
        public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
        {
            if (proj.type != ModContent.ProjectileType<global::CAmod.Projectiles.UnlimitedBonusHit>())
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
            GlassCannonPlayer.PlayBonusHitSound(target.Center);
            Projectile.NewProjectile(Player.GetSource_OnHit(target), target.Center, Microsoft.Xna.Framework.Vector2.Zero,
                ModContent.ProjectileType<global::CAmod.Projectiles.UnlimitedBonusHit>(), damage, 0f, Player.whoAmI, target.whoAmI);
        }

        internal static float ActivationVolumeAtTick(int age) =>
            age < 120 ? 1f : Math.Clamp((180 - age) / 60f, 0f, 1f);

        private void StartActivationSound()
        {
            if (Main.dedServ || Player.whoAmI != Main.myPlayer) return;
            StopActivationSound();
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
            state.ChargeTicks = Math.Clamp(charge, 0, ChargeDuration);
            state.ActiveTicks = Math.Clamp(active, 0, 5400);
            state.GrowthTicks = Math.Clamp(growth, 0, 5400);
            state.GrowthPauseTicks = Math.Clamp(pause, 0, GrowthPauseDuration);
            if (Main.netMode == NetmodeID.Server) state.SendState(-1, sender);
        }
    }
}
