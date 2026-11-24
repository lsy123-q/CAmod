using System.Collections.Generic;
using CalamityMod;
using CalamityMod.Items;
using CalamityMod.Items.Accessories;
using Terraria.ID;
using Terraria;
using Terraria.ModLoader;

namespace CAmod.Globals
{
    // Use world downed flags, independent of the wearer's equipment and personal progression.
    public sealed class ArcaneAccessoryPricing : GlobalItem
    {
        private static bool IsArcane(Item item) => (item.ModItem?.Mod.Name is "CAmod" or "asd")
            && item.ModItem.Name is "BloodMage" or "DimensionGate" or "GlassCannon"
                or "LeafShield" or "Pyromancer" or "PhantomDragonLauncher";

        public static int GetValue() => (int)((long)GetTierValue() * 3 / 2);

        private static int GetTierValue()
        {
            // Auric equipment, including Rampart of Deities, uses this price in current Calamity.
            if (DownedBossSystem.downedYharon || DownedBossSystem.downedExoMechs || DownedBossSystem.downedCalamitas)
                return ContentSamples.ItemsByType.TryGetValue(ModContent.ItemType<RampartofDeities>(), out Item rampart)
                    ? rampart.value : CalamityGlobalItem.RarityVioletBuyPrice;
            if (DownedBossSystem.downedDoG)
                return CalamityGlobalItem.RarityDarkBlueBuyPrice;
            if (DownedBossSystem.downedProvidence || DownedBossSystem.downedCeaselessVoid
                || DownedBossSystem.downedStormWeaver || DownedBossSystem.downedSignus
                || DownedBossSystem.downedPolterghast || DownedBossSystem.downedBoomerDuke)
                return CalamityGlobalItem.RarityPureGreenBuyPrice;
            if (NPC.downedMoonlord || DownedBossSystem.downedGuardians || DownedBossSystem.downedDragonfolly)
                return CalamityGlobalItem.RarityTurquoiseBuyPrice;
            if (NPC.downedAncientCultist || DownedBossSystem.downedAstrumDeus)
                return CalamityGlobalItem.RarityPurpleBuyPrice;
            if (NPC.downedFishron || NPC.downedEmpressOfLight)
                return CalamityGlobalItem.RarityCyanBuyPrice;
            if (NPC.downedGolemBoss || DownedBossSystem.downedRavager || DownedBossSystem.downedPlaguebringer
                || DownedBossSystem.downedAstrumAureus || DownedBossSystem.downedLeviathan)
                return CalamityGlobalItem.RarityYellowBuyPrice;
            if (NPC.downedPlantBoss)
                return CalamityGlobalItem.RarityLimeBuyPrice;
            if (NPC.downedMechBoss1 && NPC.downedMechBoss2 && NPC.downedMechBoss3
                || DownedBossSystem.downedCalamitasClone)
                return CalamityGlobalItem.RarityLightPurpleBuyPrice;
            if (NPC.downedMechBossAny || DownedBossSystem.downedCryogen
                || DownedBossSystem.downedAquaticScourge || DownedBossSystem.downedBrimstoneElemental)
                return CalamityGlobalItem.RarityPinkBuyPrice;
            if (Main.hardMode || NPC.downedQueenSlime)
                return CalamityGlobalItem.RarityLightRedBuyPrice;
            if (NPC.downedBoss3 || NPC.downedDeerclops || DownedBossSystem.downedSlimeGod)
                return CalamityGlobalItem.RarityOrangeBuyPrice;
            if (NPC.downedBoss2 || NPC.downedQueenBee || DownedBossSystem.downedHiveMind
                || DownedBossSystem.downedPerforator)
                return CalamityGlobalItem.RarityGreenBuyPrice;
            if (NPC.downedBoss1 || NPC.downedSlimeKing || DownedBossSystem.downedDesertScourge
                || DownedBossSystem.downedCrabulon)
                return CalamityGlobalItem.RarityBlueBuyPrice;
            return CalamityGlobalItem.RarityWhiteBuyPrice;
        }

        public override void SetDefaults(Item entity)
        {
            if (IsArcane(entity)) entity.value = GetValue();
        }

        public override void UpdateInventory(Item item, Player player)
        {
            if (IsArcane(item)) item.value = GetValue();
        }

        public override void UpdateEquip(Item item, Player player)
        {
            if (IsArcane(item)) item.value = GetValue();
        }

        public override void UpdateVanity(Item item, Player player)
        {
            if (IsArcane(item)) item.value = GetValue();
        }

        public override bool PreDrawInInventory(Item item, Microsoft.Xna.Framework.Graphics.SpriteBatch spriteBatch,
            Microsoft.Xna.Framework.Vector2 position, Microsoft.Xna.Framework.Rectangle frame,
            Microsoft.Xna.Framework.Color drawColor, Microsoft.Xna.Framework.Color itemColor,
            Microsoft.Xna.Framework.Vector2 origin, float scale)
        {
            // Refresh chest/shop items before the vanilla price tooltip is assembled.
            if (IsArcane(item)) item.value = GetValue();
            return true;
        }
        public override void ModifyTooltips(Item item, List<TooltipLine> tooltips)
        {
            if (IsArcane(item)) item.value = GetValue();
        }
    }
}