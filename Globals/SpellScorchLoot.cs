using CAmod.Items;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ModLoader;

namespace CAmod.Globals
{
    public class SpellScorchLoot : GlobalNPC
    {
        public override void ModifyNPCLoot(NPC npc, NPCLoot npcLoot)
        {
            int itemType;
            if (npc.type == ModContent.NPCType<CalamityMod.NPCs.BrimstoneElemental.BrimstoneElemental>()
                || npc.type == ModContent.NPCType<CalamityMod.NPCs.CalClone.CalamitasClone>())
                itemType = ModContent.ItemType<SpellScorchBrimstone>();
            else if (npc.type == ModContent.NPCType<CalamityMod.NPCs.Providence.Providence>()
                || npc.type == ModContent.NPCType<CalamityMod.NPCs.ProfanedGuardians.ProfanedGuardianCommander>())
                itemType = ModContent.ItemType<SpellScorchHoly>();
            else if (npc.type == ModContent.NPCType<CalamityMod.NPCs.DevourerofGods.DevourerofGodsHead>())
                itemType = ModContent.ItemType<SpellScorchGodSlayer>();
            else if (npc.type == ModContent.NPCType<CalamityMod.NPCs.Yharon.Yharon>())
                itemType = ModContent.ItemType<SpellScorchDragonfire>();
            else
                return;

            // Direct boss drop, 25% in every difficulty (including Expert/Master).
            npcLoot.Add(ItemDropRule.Common(itemType, 4));
        }
    }
}
