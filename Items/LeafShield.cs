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

            player.GetDamage(DamageClass.Magic) += 0.15f;
            player.GetCritChance(DamageClass.Magic) += 5f;

            // 5% base + 0.5% per stage, using integer arithmetic to avoid float truncation.
            int bonusLife = (int)((long)player.statLifeMax * (10 + count) / 200);
            player.statLifeMax2 += bonusLife;
            player.endurance += 0.05f;

            player.statManaMax2 += 100;
            player.manaCost -= .10f;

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

            float bonusMagicDamage = 15f;
            float bonusMagicCrit = 5f;

            float bonusLifePercent = 5f + stage * (20f / 40f);
            int bonusMana = 100;
            float manaCostReduction = 10f;

            float progress = (stage / 40f) * 100f;
            float cooldownReductionSec = stage * 1f;
            float lastcool = LeafWardSystem.HasPerfectLeafArmor(Main.LocalPlayer) ? 1f : 50f - cooldownReductionSec;

            string keyText = KeySystem.leafshield.GetAssignedKeys().Count > 0
                ? KeySystem.leafshield.GetAssignedKeys()[0]
                : Terraria.Localization.Language.GetTextValue("Mods.CAmod.UI.Unbound");

            // Edit the complete tooltip in Items.LeafShield.Tooltip in either language file.
            string text = Terraria.Localization.Language.GetTextValue("Mods.CAmod.Items.LeafShield.Tooltip",
                keyText, progress, bonusMagicDamage, bonusMagicCrit, bonusLifePercent, 5,
                stage * 1.25f, stage * 2.5f, bonusMana, manaCostReduction, lastcool);
            string[] lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
                tooltips.Add(new TooltipLine(Mod, "LeafTooltip" + i, lines[i]));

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
