using System;
using System.Linq;
using Terraria.ObjectData;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.UI;
using Terraria.DataStructures;
using Terraria.WorldBuilding;
namespace CAmod.Systems;
public sealed class LeafShieldChestSystem : ModSystem
{
 private RenderTarget2D maskedGlow;
 private bool maskingPlayer;
 private readonly BlendState erase = new BlendState {
  ColorSourceBlend=Blend.Zero,ColorDestinationBlend=Blend.InverseSourceAlpha,
  AlphaSourceBlend=Blend.Zero,AlphaDestinationBlend=Blend.InverseSourceAlpha
 };
 public override void Load(){if(!Main.dedServ)On_PlayerDrawLayers.DrawPlayer_RenderAllLayers+=MaskPlayer;}
 public override void Unload(){if(!Main.dedServ){On_PlayerDrawLayers.DrawPlayer_RenderAllLayers-=MaskPlayer;Main.QueueMainThreadAction(()=>{maskedGlow?.Dispose();erase.Dispose();});}}
 private void MaskPlayer(On_PlayerDrawLayers.orig_DrawPlayer_RenderAllLayers orig,ref PlayerDrawSet info)
 {
  if(!maskingPlayer){orig(ref info);return;}
  foreach(var entry in info.DrawDataCache)if(entry.texture!=null)entry.Draw(Main.spriteBatch);
 }
 private Point chest=new(-1,-1);
 public override void ClearWorld()=>chest=new(-1,-1);
 public override void SaveWorldData(TagCompound tag){tag["leafChestX"]=chest.X;tag["leafChestY"]=chest.Y;}
 public override void LoadWorldData(TagCompound tag)=>chest=tag.ContainsKey("leafChestX")?new(tag.GetInt("leafChestX"),tag.GetInt("leafChestY")):new(-1,-1);
 public override void NetSend(System.IO.BinaryWriter w){w.Write(chest.X);w.Write(chest.Y);}
 public override void NetReceive(System.IO.BinaryReader r)=>chest=new(r.ReadInt32(),r.ReadInt32());
 public override void PostWorldGen()
 {
  // Runs after all generation passes, including Infernum's abyss replacement.
  int minX=CalamityMod.World.Abyss.AtLeftSideOfWorld?45:Main.maxTilesX-600;
  int maxX=CalamityMod.World.Abyss.AtLeftSideOfWorld?600:Main.maxTilesX-45;
  var candidates=new List<Point>();
  var wallCandidates=new List<Point>();
  var islands=new Dictionary<Point,bool>();
  bool infernum=ModLoader.HasMod("InfernumMode");
  int top=(int)Main.rockLayer-24;
  int bottom=(int)(Main.rockLayer+Main.maxTilesY*0.145)-12;
  if(Main.remixWorld)
  {
   int start=CalamityMod.World.SulphurousSea.YStart;
   top=start-(int)((Main.maxTilesY-200)*0.4f)-24;
   bottom=start-(int)((Main.maxTilesY-200)*0.2f)-12;
  }
  // Infernum replaces the layout; retain terrain-based depth discovery there.
  if(infernum){top=(int)Main.worldSurface;bottom=Main.maxTilesY-200;}
  top=Math.Max(10,top);bottom=Math.Min(Main.maxTilesY-200,bottom);
  var cal=ModLoader.GetMod("CalamityMod");
  int gravel=cal.Find<ModTile>("AbyssGravel").Type,plant=cal.Find<ModTile>("PlantyMush").Type;
  for(int y=top;y<bottom;y++)
  {
   for(int x=minX;x<maxX;x++)
   {
    Tile t=Main.tile[x,y];if(!t.HasTile || (t.TileType!=gravel && t.TileType!=plant))continue;
    if(Main.tile[x,y-1].LiquidAmount<100 || (Main.tile[x,y-1].HasTile && !CanClearDecoration(x,y-1)))continue;
    bool island=IsDetachedIsland(new Point(x,y),islands);
    bool safe=true;
    // Require naturally open water above a four-tile-wide solid ledge.
    for(int dx=-1;dx<=2 && safe;dx++)
    {
     if(!SolidGround(x+dx,y)){safe=false;break;}
     for(int dy=-4;dy<0;dy++)
     {Tile space=Main.tile[x+dx,y+dy];if((space.HasTile && !CanClearDecoration(x+dx,y+dy)) || space.LiquidAmount<100){safe=false;break;}}
    }
    // Keep a five-tile margin around the 2x2 chest footprint. Decorations impose no spacing rule.
    for(int dx=-5;dx<=6 && safe;dx++)for(int dy=-7;dy<=4;dy++)
    {Tile q=Main.tile[x+dx,y+dy];if(q.HasTile && Main.tileContainer[q.TileType]){safe=false;break;}}
    if(safe)(island?candidates:wallCandidates).Add(new Point(x,y));
   }
  }
  // Randomly choose a valid second-layer abyss island; preserve existing chest sites.
  while(candidates.Count>0 || wallCandidates.Count>0)
  {
   var pool=candidates.Count>0?candidates:wallCandidates;
   int n=WorldGen.genRand.Next(pool.Count);Point pt=pool[n];pool.RemoveAt(n);
   int x=pt.X,y=pt.Y;
   for(int dx=-1;dx<=2;dx++)for(int dy=-4;dy<0;dy++)
    if(CanClearDecoration(x+dx,y+dy))ClearDecoration(x+dx,y+dy);
   for(int dx=-1;dx<=2;dx++){WorldGen.PlaceTile(x+dx,y,gravel,true,true);Tile floor=Main.tile[x+dx,y];floor.Slope=0;floor.IsHalfBlock=false;}
   int id=WorldGen.PlaceChest(x,y-1,(ushort)ModContent.TileType<global::CAmod.Tiles.LeafShieldChest>(),false,0);
   if(id<0)continue;
   Main.chest[id].item[0].SetDefaults(ModContent.ItemType<global::CAmod.Items.LeafShield>());
   FillExtraLoot(Main.chest[id]);
   chest=new Point(Main.chest[id].x,Main.chest[id].y);return;
  }
  Mod.Logger.Error("Leaf Shield chest generation failed: no valid second-layer abyss island site found.");
 }
 private static bool CanClearDecoration(int x,int y)
 {
  Tile t=Main.tile[x,y];
  if(!t.HasTile || Main.tileContainer[t.TileType] || Main.tileSolid[t.TileType])return false;
  ModTile modTile=TileLoader.GetTile(t.TileType);
  if(modTile==null)return Main.tileCut[t.TileType];
  if(modTile.Mod.Name!="CalamityMod")return false;
  string ns=modTile.GetType().Namespace ?? "";
  bool abyssAmbient=ns.StartsWith("CalamityMod.Tiles.Abyss.AbyssAmbient") ||
   (ns=="CalamityMod.Tiles.Abyss" && modTile.Name.StartsWith("SulphuricFossil"));
  // These objects use custom loot callbacks; they are not disposable scenery.
  if(!abyssAmbient || modTile.Name.StartsWith("PirateCrate") || modTile.Name=="MassiveRarePearl")return false;
  var drops=modTile.GetItemDrops(x,y);
  // null means use tModLoader's registered/default style drop, not an empty sequence.
  if(drops==null)
   return TileLoader.GetItemDropFromTypeAndStyle(t.TileType,TileObjectData.GetTileStyle(t))<=0;
  return !drops.Any(item=>item!=null && !item.IsAir);
 }
 private static void ClearDecoration(int x,int y)
 {
  Tile t=Main.tile[x,y];int type=t.TileType;
  var data=TileObjectData.GetTileData(t);
  if(data==null){t.HasTile=false;return;}
  int column=t.TileFrameX%data.CoordinateFullWidth/(data.CoordinateWidth+data.CoordinatePadding);
  int row=0,offset=t.TileFrameY%data.CoordinateFullHeight;
  while(row<data.Height-1 && offset>=data.CoordinateHeights[row]+data.CoordinatePadding)
   {offset-=data.CoordinateHeights[row]+data.CoordinatePadding;row++;}
  int left=x-column,top=y-row;
  // Remove the entire overlapping ornament, including parts outside the chest footprint.
  for(int dx=0;dx<data.Width;dx++)for(int dy=0;dy<data.Height;dy++)
  {
   Tile part=Main.tile[left+dx,top+dy];
   if(part.HasTile && part.TileType==type)part.HasTile=false;
  }
 }
 private static bool SolidGround(int x,int y)
 {
  Tile t=Main.tile[x,y];
  return t.HasTile && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType];
 }
 private static bool IsDetachedIsland(Point start,Dictionary<Point,bool> cache)
 {
  if(cache.TryGetValue(start,out bool known))return known;
  var visited=new HashSet<Point>{start};var queue=new Queue<Point>();queue.Enqueue(start);
  int minX=start.X,maxX=start.X,minY=start.Y,maxY=start.Y;
  bool detached=true;
  while(queue.Count>0 && detached)
  {
   Point p=queue.Dequeue();
   if(cache.TryGetValue(p,out known) && !known){detached=false;break;}
   minX=Math.Min(minX,p.X);maxX=Math.Max(maxX,p.X);
   minY=Math.Min(minY,p.Y);maxY=Math.Max(maxY,p.Y);
   // Generated abyss islands are small; exterior terrain extends far beyond these bounds.
   if(p.X<40 || p.X>=Main.maxTilesX-40 || p.Y<10 || p.Y>=Main.maxTilesY-200 ||
    maxX-minX>200 || maxY-minY>110 || visited.Count>12000){detached=false;break;}
   for(int direction=0;direction<4;direction++)
   {
    Point next=new(p.X+(direction==0?-1:direction==1?1:0),p.Y+(direction==2?-1:direction==3?1:0));
    if(SolidGround(next.X,next.Y) && visited.Add(next))queue.Enqueue(next);
   }
  }
  foreach(Point p in visited)cache[p]=detached;
  return detached;
 }
 private static void FillExtraLoot(Chest c)
 {
  // Calamity's ordinary/biome chest secondary loot, leaving slot zero for Leaf Shield.
  int slot=1;
  void Put(int type,int min,int max){c.item[slot].SetDefaults(type);c.item[slot++].stack=WorldGen.genRand.Next(min,max+1);}
  Put(WorldGen.genRand.NextBool()?GenVars.goldBar:GenVars.silverBar,3,10);
  if(WorldGen.genRand.NextBool())Put(ItemID.HolyArrow,25,50);
  int[] potions={ItemID.SpelunkerPotion,ItemID.FeatherfallPotion,ItemID.NightOwlPotion,ItemID.WaterWalkingPotion,ItemID.ArcheryPotion,ItemID.GravitationPotion};
  if(WorldGen.genRand.NextBool())Put(potions[WorldGen.genRand.Next(potions.Length)],1,2);
  int[] other={ItemID.ThornsPotion,ItemID.WaterWalkingPotion,ItemID.InvisibilityPotion,ItemID.ManaRegenerationPotion,ItemID.TeleportationPotion,ItemID.TrapsightPotion,ItemID.TrapsightPotion};
  if(WorldGen.genRand.NextBool())Put(other[WorldGen.genRand.Next(other.Length)],1,2);
  if(WorldGen.genRand.NextBool())Put(ItemID.RecallPotion,1,2);
  Put(ItemID.GoldCoin,1,2);
 }
 public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)=>
  layers.Insert(0,new LegacyGameInterfaceLayer("CAmod: Silva legacy glow",DrawOverlay,InterfaceScaleType.Game));
 private bool Visible=>!Main.gameMenu && NPC.downedBoss3 && chest.X>=0 &&
  new Rectangle((int)Main.screenPosition.X-100,(int)Main.screenPosition.Y-100,Main.screenWidth+200,Main.screenHeight+200).Intersects(new Rectangle(chest.X*16,chest.Y*16,32,36));
 public override void PostDrawTiles()
 {
  if(!Visible)return;
  int id=Chest.FindChest(chest.X,chest.Y);if(id<0)return;
  var device=Main.graphics.GraphicsDevice;var batch=Main.spriteBatch;
  var targets=device.GetRenderTargets();var viewport=device.Viewport;
  var state=new global::CAmod.Internal.ParticleLibrary.Core.SpriteBatchState(batch);
  if(state.BeginCalled)batch.End();
  try
  {
   if(maskedGlow==null || maskedGlow.IsDisposed || maskedGlow.IsContentLost){maskedGlow?.Dispose();maskedGlow=new RenderTarget2D(device,32,36,false,SurfaceFormat.Color,DepthFormat.None);}
   device.SetRenderTarget(maskedGlow);device.Clear(Color.Transparent);
   batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,DepthStencilState.None,RasterizerState.CullNone);
   var tex=ModContent.Request<Texture2D>("CAmod/Tiles/LeafShieldChestGlow").Value;
   for(int dx=0;dx<2;dx++)for(int dy=0;dy<2;dy++)
   {
    Tile t=Main.tile[chest.X+dx,chest.Y+dy];
    if(t.HasTile && t.TileType==ModContent.TileType<global::CAmod.Tiles.LeafShieldChest>())
     batch.Draw(tex,new Vector2(dx*16,dy*16),new Rectangle(t.TileFrameX,t.TileFrameY+Main.chest[id].frame*38,16,dy==0?16:18),Color.White);
   }
   batch.End();
   Vector2 origin=new Vector2(chest.X*16,chest.Y*16)-Main.screenPosition;
   batch.Begin(SpriteSortMode.Immediate,erase,SamplerState.PointClamp,DepthStencilState.None,RasterizerState.CullNone,null,Matrix.CreateTranslation(-origin.X,-origin.Y,0));
   maskingPlayer=true;
   foreach(Player player in Main.ActivePlayers)
   {
    if(player.dead || Vector2.DistanceSquared(player.Center,new Vector2(chest.X*16,chest.Y*16))>400*400)continue;
    Main.PlayerRenderer.DrawPlayer(Main.Camera,player,player.position+new Vector2(0,player.gfxOffY),player.fullRotation,player.fullRotationOrigin);
   }
   batch.End();
  }
  finally
  {
   maskingPlayer=false;
   if(new global::CAmod.Internal.ParticleLibrary.Core.SpriteBatchState(batch).BeginCalled)batch.End();
   device.SetRenderTargets(targets);device.Viewport=viewport;
   if(state.BeginCalled)global::CAmod.Internal.ParticleLibrary.Core.SpriteBatchState.Apply(batch,in state);
  }
 }
 private bool DrawOverlay()
 {
  if(!Visible || maskedGlow==null || maskedGlow.IsDisposed)return true;
  var batch=Main.spriteBatch;var state=new global::CAmod.Internal.ParticleLibrary.Core.SpriteBatchState(batch);
  if(state.BeginCalled)batch.End();
  try
  {
   batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,DepthStencilState.None,RasterizerState.CullNone,null,Main.GameViewMatrix.TransformationMatrix);
   batch.Draw(maskedGlow,new Vector2(chest.X*16,chest.Y*16)-Main.screenPosition,Color.White);
   batch.End();
  }
  finally{if(state.BeginCalled)global::CAmod.Internal.ParticleLibrary.Core.SpriteBatchState.Apply(batch,in state);}
  return true;
 }
}
