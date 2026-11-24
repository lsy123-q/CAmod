using CAmod.Globals;
using Terraria;
using Terraria.ModLoader;

namespace CAmod.Systems
{
    public sealed class PyromancerBrandUpdateSystem : ModSystem
    {
        public override void PostUpdateNPCs()
        {
            // Match ordinary post-AI damage timing. In particular, DoG's body must not
            // latch phase2Started between the head's AI and the remaining segment AIs.
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC npc = Main.npc[i];
                if (npc.active && npc.life > 0)
                    npc.GetGlobalNPC<PyromancerBrandGlobalNPC>().UpdateAfterNPCs(npc);
            }
        }
    }
}
