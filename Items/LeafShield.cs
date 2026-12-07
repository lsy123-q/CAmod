using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using CAmod.Players;
using System.Collections.Generic;
using System;
using Microsoft.Xna.Framework;
using CAmod.Systems;
using Steamworks;

namespace CAmod.Items
{
    public class LeafShield : ModItem
    {
        public override void SetStaticDefaults()
        {
        }

        public override void SetDefaults()
        {
            Item.width = 28;
            Item.height = 28;
            Item.accessory = true;
            Item.rare = ModContent.RarityType<Rarities.ArcaneGreen>();
        }

        public override void UpdateInventory(Player players)
        {
            int stage = LeafWardSystem.GetLeafShieldStage(players);

            Item.value = global::CAmod.Globals.ArcaneAccessoryPricing.GetValue();
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            var modPlayer = player.GetModPlayer<LeafWardPlayer>();

            modPlayer.leafShieldEquipped = true;

            // Calamity's current abyss system uses darkness reduction instead of integer light levels.
            player.GetModPlayer<global::CalamityMod.CalPlayer.CalamityPlayer>().abyssDarkness -= 2f;

            if (!hideVisual)
                modPlayer.leafShieldVisible = true;

            int count = LeafWardSystem.GetLeafShieldStage(player);

            // =========================
            // 스탯 적용
            // =========================

            player.GetDamage(DamageClass.Magic) += count * 0.005f + 0.05f;
            player.GetCritChance(DamageClass.Magic) += count * 0.25f + 2.5f;

            // 5% base + 0.5% per stage, using integer arithmetic to avoid float truncation.
            int bonusLife = (int)((long)player.statLifeMax * (10 + count) / 200);
            player.statLifeMax2 += bonusLife;

            

            player.statManaMax2 += count * 2 + 20;
            player.manaCost -= .02f + count * .002f;

            // =========================
            // 가격 계산
            // =========================

            Item.value = global::CAmod.Globals.ArcaneAccessoryPricing.GetValue();
        }

        public override void UpdateVanity(Player player2)
        {
            int stage = LeafWardSystem.GetLeafShieldStage(player2);

            Item.value = global::CAmod.Globals.ArcaneAccessoryPricing.GetValue();
        }

        public override bool PreDrawTooltipLine(DrawableTooltipLine line, ref int yOffset)
        {
            if (line.Mod == "Terraria" && line.Name == "ItemName")
            {
                Rarities.ArcaneGreen.Draw(Item, line);
                return false;
            }

            return true;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.RemoveAll(l => l.Mod == "Terraria" && l.Name.StartsWith("Tooltip"));

            int stage = LeafWardSystem.GetLeafShieldStage(Main.LocalPlayer);

            float bonusMagicDamage = stage * 0.5f + 5f;
            float bonusMagicCrit = stage * 0.25f + 2.5f;

            float bonusLifePercent = 5f + stage * (20f / 40f);
            int bonusLifeRegen = (int)Math.Ceiling(1f + stage * (4f / 40f));
            int bonusMana = stage * 2 + 20;
            float manaCostReduction = 2f + stage * .2f;

            float progress = (stage / 40f) * 100f;
            float cooldownReductionSec = stage * 0.25f;
            float lastcool = stage >= 40 ? 1f : 20f - cooldownReductionSec;

            string keyText = KeySystem.leafshield.GetAssignedKeys().Count > 0
                ? KeySystem.leafshield.GetAssignedKeys()[0]
                : Terraria.Localization.Language.GetTextValue("Mods.CAmod.UI.Unbound");

            tooltips.Add(new TooltipLine(Mod, "L1",
                Terraria.Localization.Language.GetTextValue("Mods.CAmod.UI.LeafActivate", keyText)));

            tooltips.Add(new TooltipLine(Mod, "L3",
                Terraria.Localization.Language.GetTextValue("Mods.CAmod.UI.LeafDebuff")));

            tooltips.Add(new TooltipLine(Mod, "L4",
                Terraria.Localization.Language.GetTextValue("Mods.CAmod.UI.LeafLight")));

            tooltips.Add(new TooltipLine(Mod, "L5",
                Terraria.Localization.Language.GetTextValue("Mods.CAmod.UI.LeafGrowth")));

            tooltips.Add(new TooltipLine(Mod, "L6",
                Terraria.Localization.Language.GetTextValue("Mods.CAmod.UI.LeafProgress", progress)));

            tooltips.Add(new TooltipLine(Mod, "L7",
                Terraria.Localization.Language.GetTextValue("Mods.CAmod.UI.LeafBonuses")));

            tooltips.Add(new TooltipLine(Mod, "L8",
                Terraria.Localization.Language.GetTextValue("Mods.CAmod.UI.LeafDamage", bonusMagicDamage)));

            tooltips.Add(new TooltipLine(Mod, "L9",
                Terraria.Localization.Language.GetTextValue("Mods.CAmod.UI.LeafCrit", bonusMagicCrit)));

            tooltips.Add(new TooltipLine(Mod, "L10",
                Terraria.Localization.Language.GetTextValue("Mods.CAmod.UI.LeafLife", bonusLifePercent)));

            tooltips.Add(new TooltipLine(Mod, "L11",
                Terraria.Localization.Language.GetTextValue("Mods.CAmod.UI.LeafRegen", bonusLifeRegen)));

            tooltips.Add(new TooltipLine(Mod, "L12",
                Terraria.Localization.Language.GetTextValue("Mods.CAmod.UI.LeafMana", bonusMana)));
            tooltips.Add(new TooltipLine(Mod, "LeafManaCost",
                Terraria.Localization.Language.GetTextValue("Mods.CAmod.UI.LeafManaCost", manaCostReduction)));

            tooltips.Add(new TooltipLine(Mod, "L13",
                Terraria.Localization.Language.GetTextValue("Mods.CAmod.UI.LeafCooldown", lastcool)));
        }

        public override void AddRecipes()
        {
            try
            {
                if (!ModLoader.TryGetMod("CalamityMod", out Mod calamity))
                    return;

                Recipe recipe = CreateRecipe();

                recipe.AddIngredient(
                    ModContent.ItemType<Materials.AncientEmblem>(), 1);

                recipe.AddIngredient(
                    calamity.Find<ModItem>("StrangeOrb").Type, 1);

                recipe.AddIngredient(
                    calamity.Find<ModItem>("PlantyMush").Type, 15);

                recipe.AddTile(TileID.DemonAltar);
                recipe.Register();
            }
            catch
            {
            }
        }
    }
}
