using Microsoft.Xna.Framework;
using CAmod.Projectiles;
using System.IO;
using CAmod.Systems;

using CAmod.NPCs;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CAmod.Players
{
    public class CreatureLauncherPlayer : ModPlayer
    {
        public const byte TargetPacket = 3;

        public bool HiveEquipped, TentacleEquipped, SharkEquipped;
        private readonly int[] charges = new int[3];
        private readonly int[] chargeTimers = new int[3];
        private readonly int[] shotTimers = new int[3];
        private readonly int[] targets = { -1, -1, -1 };
        private int requestCooldown;

        public override void ResetEffects()
        {
            HiveEquipped = TentacleEquipped = SharkEquipped = false;

        }

        private bool Equipped(int kind) => kind == 0 ? HiveEquipped : kind == 1 ? TentacleEquipped : SharkEquipped;

        public override void UpdateDead()
        {

            for (int i = 0; i < 3; i++) Clear(i);
        }

        private void Clear(int i)
        {
            charges[i] = chargeTimers[i] = shotTimers[i] = 0;
            targets[i] = -1;
        }

        public override void PostUpdate()
        {
            if (requestCooldown > 0) requestCooldown--;
            // NPC creation and all charges are authoritative on the server.
            if (Main.netMode == NetmodeID.MultiplayerClient) return;
            for (int i = 0; i < 3; i++)
            {
                if (!Equipped(i) || Player.dead) { Clear(i); continue; }
                if (++chargeTimers[i] >= 300)
                {
                    chargeTimers[i] = 0;
                    charges[i] = System.Math.Min(5, charges[i] + 1);
                }
                if (targets[i] < 0) continue;
                if (charges[i] == 0 || !CanTarget(i, Main.npc[targets[i]]))
                {
                    targets[i] = -1;
                    shotTimers[i] = 0;
                    continue;
                }
                if (++shotTimers[i] < 15) continue;
                shotTimers[i] = 0;
                int type = i == 0 ? ModContent.NPCType<LauncherHiveNPC>()
                    : i == 1 ? ModContent.NPCType<LauncherTentacleNPC>()
                    : ModContent.NPCType<LauncherSharkNPC>();
                int index = NPC.NewNPC(Player.GetSource_FromThis(), (int)Player.Center.X,
                    (int)Player.Center.Y, type, ai0: targets[i], ai1: Player.whoAmI);
                if (index < Main.maxNPCs)
                {
                    Main.npc[index].Center = Player.Center;
                    Main.npc[index].netUpdate = true;
                    charges[i]--;
                }
                if (charges[i] == 0) targets[i] = -1;
            }
        }

        private void RequestTarget(NPC target)
        {
            if (Player.whoAmI != Main.myPlayer || requestCooldown > 0 || !target.CanBeChasedBy()
                || !(HiveEquipped || TentacleEquipped || SharkEquipped)) return;
            requestCooldown = 15;
            if (Main.netMode != NetmodeID.MultiplayerClient) { QueueTarget(target.whoAmI); return; }
            ModPacket packet = Mod.GetPacket();
            packet.Write(TargetPacket);
            packet.Write((short)target.whoAmI);
            packet.Write(target.type);
            packet.Send();
        }

        private static bool CanTarget(int kind, NPC npc) =>
            npc.CanBeChasedBy();

        private void QueueTarget(int index)
        {
            if (!Player.active || Player.dead || index < 0 || index >= Main.maxNPCs) return;
            for (int i = 0; i < 3; i++)
                if (Equipped(i) && charges[i] > 0 && targets[i] < 0 && CanTarget(i, Main.npc[index]))
                {
                    targets[i] = index;
                    shotTimers[i] = 15;
                }
        }

        public static void HandlePacket(BinaryReader reader, int sender)
        {
            int index = reader.ReadInt16();
            int type = reader.ReadInt32();
            if (Main.netMode != NetmodeID.Server || sender < 0 || sender >= Main.maxPlayers
                || index < 0 || index >= Main.maxNPCs || Main.npc[index].type != type) return;
            Main.player[sender].GetModPlayer<CreatureLauncherPlayer>().QueueTarget(index);
        }

        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (damageDone > 0 && proj.DamageType.CountsAsClass(DamageClass.Magic)) RequestTarget(target);
        }

        public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (damageDone > 0 && hit.DamageType.CountsAsClass(DamageClass.Magic)) RequestTarget(target);
        }
    }
}
