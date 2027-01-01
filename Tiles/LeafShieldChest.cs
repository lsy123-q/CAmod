using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.GameContent;
using Terraria.GameContent.ObjectInteractions;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ObjectData;
namespace CAmod.Tiles;
public sealed class LeafShieldChest : ModTile
{
 public override string Texture=>"CalamityMod/Tiles/FurnitureSilva/SilvaChest";
 public override void SetStaticDefaults()
 {
  Main.tileSpelunker[Type]=true;Main.tileContainer[Type]=true;Main.tileFrameImportant[Type]=true;Main.tileNoAttach[Type]=true;
  TileID.Sets.BasicChest[Type]=true;TileID.Sets.DisableSmartCursor[Type]=true;
  TileObjectData.newTile.CopyFrom(TileObjectData.Style2x2);
  TileObjectData.newTile.Origin=new Point16(0,1);
  TileObjectData.newTile.CoordinateHeights=new[]{16,18};
  TileObjectData.newTile.HookCheckIfCanPlace=new PlacementHook(Chest.FindEmptyChest, -1,0,true);
  TileObjectData.newTile.HookPostPlaceMyPlayer=new PlacementHook(Chest.AfterPlacement_Hook,-1,0,false);
  TileObjectData.newTile.AnchorInvalidTiles=new int[]{TileID.MagicalIceBlock};TileObjectData.newTile.StyleHorizontal=true;TileObjectData.newTile.LavaDeath=false;TileObjectData.newTile.LavaPlacement=LiquidPlacement.Allowed;TileObjectData.addTile(Type);
  AddMapEntry(new Color(80,160,85),Language.GetOrRegister("Mods.CAmod.Tiles.LeafShieldChest.MapEntry",()=>"Silva's Legacy"));
 }
 public override bool CanKillTile(int i,int j,ref bool blockDamaged)=>false;
 public override bool TileFrame(int i,int j,ref bool resetFrame,ref bool noBreak){noBreak=true;return false;}
 public override bool CanExplode(int i,int j)=>false;
 public override void KillTile(int i,int j,ref bool fail,ref bool effectOnly,ref bool noItem){fail=true;noItem=true;}
 public override bool HasSmartInteract(int i,int j,SmartInteractScanSettings settings)=>NPC.downedBoss3;
 public override bool IsLockedChest(int i,int j)=>!NPC.downedBoss3;
 public override LocalizedText DefaultContainerName(int frameX,int frameY)=>Language.GetText("Mods.CAmod.Tiles.LeafShieldChest.MapEntry");
 public override bool RightClick(int i,int j)
 {
  if(!NPC.downedBoss3)return true;
  return OpenChest(i,j);
 }
        private static bool OpenChest(int i, int j)
        {
            Player player = Main.LocalPlayer;
            Tile tile = Main.tile[i, j];
            Main.mouseRightRelease = false;
            int left = i;
            int top = j;
            if (tile.TileFrameX % 36 != 0)
            {
                left--;
            }
            if (tile.TileFrameY != 0)
            {
                top--;
            }
            if (player.sign >= 0)
            {
                SoundEngine.PlaySound(SoundID.MenuClose);
                player.sign = -1;
                Main.editSign = false;
                Main.npcChatText = "";
            }
            if (Main.editChest)
            {
                SoundEngine.PlaySound(SoundID.MenuTick);
                Main.editChest = false;
                Main.npcChatText = "";
            }
            if (player.editedChestName)
            {
                NetMessage.SendData(MessageID.SyncPlayerChest, -1, -1, NetworkText.FromLiteral(Main.chest[player.chest].name), player.chest, 1f, 0f, 0f, 0, 0, 0);
                player.editedChestName = false;
            }

            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                if (left == player.chestX && top == player.chestY && player.chest >= 0)
                {
                    player.chest = -1;
                    Recipe.FindRecipes();
                    SoundEngine.PlaySound(SoundID.MenuClose);
                }
                else
                {
                    NetMessage.SendData(MessageID.RequestChestOpen, -1, -1, null, left, (float)top, 0f, 0f, 0, 0, 0);
                    Main.stackSplit = 600;
                }
            }
            else
            {
                int chest = Chest.FindChest(left, top);
                if (chest >= 0)
                {
                    Main.stackSplit = 600;
                    if (chest == player.chest)
                    {
                        player.chest = -1;
                        SoundEngine.PlaySound(SoundID.MenuClose);
                    }
                    else
                    {
                        player.chest = chest;
                        Main.playerInventory = true;
                        Main.recBigList = false;
                        player.chestX = left;
                        player.chestY = top;
                        SoundEngine.PlaySound(player.chest < 0 ? SoundID.MenuOpen : SoundID.MenuTick);
                    }
                    Recipe.FindRecipes();
                }
            }
            return true;
        }


 public override bool PreDraw(int i,int j,SpriteBatch spriteBatch)
 {
  if(NPC.downedBoss3)return true;
  Tile t=Main.tile[i,j];var texture=ModContent.Request<Texture2D>("CAmod/Tiles/LeafShieldChestGray").Value;
  Vector2 off=Main.drawToScreen?Vector2.Zero:new Vector2(Main.offScreenRange);
  spriteBatch.Draw(texture,new Vector2(i*16,j*16)-Main.screenPosition+off,new Rectangle(t.TileFrameX,t.TileFrameY,16,t.TileFrameY%38==0?16:18),Lighting.GetColor(i,j));
  return false;
 }
}
