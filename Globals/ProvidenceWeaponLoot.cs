using System;
using System.Collections.Generic;
using System.Linq;
using CAmod.Items.Weapons;
using CalamityMod;
using CalamityMod.Items.TreasureBags;
using CalamityMod.Items.Weapons.Melee;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ModLoader;

namespace CAmod.Globals;

internal static class ProvidenceWeaponPool
{
    internal static bool AddFlameEcho(IEnumerable<IItemDropRule> rules)
    {
        int item = ModContent.ItemType<FlameEcho>();
        WeightedItemStack anchor = ModContent.ItemType<HolyCollider>();
        foreach (IItemDropRule rule in rules)
        {
            if (rule is DropHelper.AllOptionsAtOnceWithPityDropRule pool
                && pool.stacks.Any(stack => stack.Equals(anchor)))
            {
                WeightedItemStack addition = item;
                if (!pool.stacks.Contains(addition))
                {
                    int count = pool.stacks.Length;
                    Array.Resize(ref pool.stacks, count + 1);
                    pool.stacks[count] = addition;
                }
                // Retain Calamity's own probability, luck and guaranteed-weapon fallback.
                return true;
            }
            foreach (IItemDropRuleChainAttempt chain in rule.ChainedRules)
                if (AddFlameEcho(new[] { chain.RuleToChain })) return true;
        }
        return false;
    }
}

public sealed class ProvidenceWeaponLoot : GlobalNPC
{
    public override void ModifyNPCLoot(NPC npc, NPCLoot npcLoot)
    {
        if (npc.type != ModContent.NPCType<CalamityMod.NPCs.Providence.Providence>()) return;
        if (!ProvidenceWeaponPool.AddFlameEcho(npcLoot.Get()))
        {
            Mod.Logger.Warn("Providence's weapon pool was not found; adding Flame Echo as a separate normal-mode drop.");
            npcLoot.Add(ItemDropRule.ByCondition(new Conditions.NotExpert(), ModContent.ItemType<FlameEcho>(), 4));
        }
    }
}

public sealed class ProvidenceWeaponBagLoot : GlobalItem
{
    public override void ModifyItemLoot(Item item, ItemLoot itemLoot)
    {
        if (item.type != ModContent.ItemType<ProvidenceBag>()) return;
        if (!ProvidenceWeaponPool.AddFlameEcho(itemLoot.Get()))
        {
            Mod.Logger.Warn("Providence's bag weapon pool was not found; adding Flame Echo as a separate bag drop.");
            itemLoot.Add(ItemDropRule.Common(ModContent.ItemType<FlameEcho>(), 3));
        }
    }
}
