using CAmod.Items;
using CalamityMod.Items.TreasureBags;
using Terraria;
using Terraria.ID;
using Terraria.GameContent.ItemDropRules;
using Terraria.ModLoader;

namespace CAmod.Globals
{
    internal static class AccessoryBossDrops
    {
        // One table keeps normal boss loot and Expert/Master bag loot in sync.
        internal static (int Boss, int Bag, int Accessory)[] Entries => new[]
        {
            (ModContent.NPCType<CalamityMod.NPCs.Cryogen.Cryogen>(), ModContent.ItemType<CryogenBag>(), ModContent.ItemType<MagicAccelerator>()),
            (NPCID.QueenBee, ItemID.QueenBeeBossBag, ModContent.ItemType<HiveLauncher>()),
            (ModContent.NPCType<CalamityMod.NPCs.BrimstoneElemental.BrimstoneElemental>(), ModContent.ItemType<BrimstoneElementalBag>(), ModContent.ItemType<SpellScorchBrimstone>()),
            (ModContent.NPCType<CalamityMod.NPCs.CalClone.CalamitasClone>(), ModContent.ItemType<CalamitasCloneBag>(), ModContent.ItemType<BrimstoneFlowerAccessory>()),
            (ModContent.NPCType<CalamityMod.NPCs.Providence.Providence>(), ModContent.ItemType<ProvidenceBag>(), ModContent.ItemType<SpellScorchHoly>()),
            (ModContent.NPCType<CalamityMod.NPCs.ProfanedGuardians.ProfanedGuardianCommander>(), 0, ModContent.ItemType<SpellScorchHoly>()),
            (ModContent.NPCType<CalamityMod.NPCs.DevourerofGods.DevourerofGodsHead>(), ModContent.ItemType<DevourerofGodsBag>(), ModContent.ItemType<SpellScorchGodSlayer>()),
            (ModContent.NPCType<CalamityMod.NPCs.Yharon.Yharon>(), ModContent.ItemType<YharonBag>(), ModContent.ItemType<SpellScorchDragonfire>())
        };
    }

    public class SpellScorchLoot : GlobalNPC
    {
        public override void ModifyNPCLoot(NPC npc, NPCLoot npcLoot)
        {
            foreach (var drop in AccessoryBossDrops.Entries)
            {
                if (npc.type != drop.Boss) continue;
                npcLoot.Add(drop.Bag == 0
                    ? ItemDropRule.Common(drop.Accessory, 4)
                    : ItemDropRule.ByCondition(new Conditions.NotExpert(), drop.Accessory, 4));
            }
        }
    }

    public sealed class AccessoryBossBagLoot : GlobalItem
    {
        public override void ModifyItemLoot(Item item, ItemLoot itemLoot)
        {
            foreach (var drop in AccessoryBossDrops.Entries)
                if (drop.Bag != 0 && item.type == drop.Bag)
                    itemLoot.Add(ItemDropRule.Common(drop.Accessory, 4));
        }
    }
}
