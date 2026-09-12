#include "AstraWorld.h"
#include "AstraCharacter.h"
#include "AstraMob.h"
#include "AstraVehicle.h"
#include "ProceduralMeshComponent.h"
#include "Components/InstancedStaticMeshComponent.h"
#include "Components/DirectionalLightComponent.h"
#include "Components/SkyLightComponent.h"
#include "Components/SkyAtmosphereComponent.h"
#include "Components/ExponentialHeightFogComponent.h"
#include "Engine/DirectionalLight.h"
#include "Engine/SkyLight.h"
#include "Engine/ExponentialHeightFog.h"
#include "Engine/StaticMesh.h"
#include "EngineUtils.h"
#include "Kismet/GameplayStatics.h"
#include "Materials/MaterialInstanceDynamic.h"
#include "Sound/SoundWave.h"
#include "GameFramework/CharacterMovementComponent.h"
#include "Misc/CommandLine.h"

namespace
{
constexpr int32 MinZ=-32, MaxZ=127, Depth=MaxZ-MinZ+1;
const FIntVector Dirs[6]={{1,0,0},{-1,0,0},{0,1,0},{0,-1,0},{0,0,1},{0,0,-1}};
int32 FloorChunk(int32 V) { return FMath::FloorToInt(V/16.f); }
int32 Index(int32 X,int32 Y,int32 Z) { return (Z-MinZ)*256+Y*16+X; }
uint32 Hash(int32 X,int32 Y,int32 Z,int32 Seed)
{
 uint32 H=uint32(X)*374761393u+uint32(Y)*668265263u+uint32(Z)*2147483647u+uint32(Seed);
 H=(H^(H>>13))*1274126177u; return H^(H>>16);
}
float Noise(float X,float Y,int32 Seed,float Scale)
{ return FMath::PerlinNoise2D(FVector2D(X*Scale+Seed*.0137f,Y*Scale-Seed*.0213f)); }
int32 B(const TCHAR* Key) { static TMap<UPTRINT,int32> Cache; UPTRINT Address=reinterpret_cast<UPTRINT>(Key); if(const int32* P=Cache.Find(Address)) return *P; int32 V=Astra::Find(Key); Cache.Add(Address,V); return V; }
}

AAstraChunk::AAstraChunk()
{
 PrimaryActorTick.bCanEverTick=false;
 Mesh=CreateDefaultSubobject<UProceduralMeshComponent>(TEXT("CulledVoxelMesh"));
 RootComponent=Mesh; Mesh->bUseAsyncCooking=true; Mesh->bUseComplexAsSimpleCollision=true;
 Mesh->SetCollisionProfileName(TEXT("BlockAll"));
 Mesh->SetCastShadow(true);
}
AAstraWorld::AAstraWorld()
{
 PrimaryActorTick.bCanEverTick=true;
 RootComponent=CreateDefaultSubobject<USceneComponent>(TEXT("WorldRoot"));
 ParticleMesh=CreateDefaultSubobject<UInstancedStaticMeshComponent>(TEXT("VoxelEffects"));
 ParticleMesh->SetupAttachment(RootComponent); ParticleMesh->SetCollisionEnabled(ECollisionEnabled::NoCollision);
 ParticleMesh->NumCustomDataFloats=3; ParticleMesh->SetCastShadow(false);
 PickupMesh=CreateDefaultSubobject<UInstancedStaticMeshComponent>(TEXT("ItemPickups"));
 PickupMesh->SetupAttachment(RootComponent); PickupMesh->SetCollisionEnabled(ECollisionEnabled::NoCollision);
 PickupMesh->NumCustomDataFloats=3;
}
AAstraWorld* AAstraWorld::Get(const UWorld* World)
{
 if(!World) return nullptr;
 for(TActorIterator<AAstraWorld> It(const_cast<UWorld*>(World));It;++It) return *It;
 return nullptr;
}
FString AAstraWorld::Key(FIntVector P,int32 Dim) const
{ return FString::Printf(TEXT("%d:%d:%d:%d"),Dim<0?Dimension:Dim,P.X,P.Y,P.Z); }

void AAstraWorld::BeginPlay()
{
 Super::BeginPlay();
 Astra::Items();
 FParse::Value(FCommandLine::Get(),TEXT("AstraCapture="),CaptureMode);
 TerrainMaterial=LoadObject<UMaterialInterface>(nullptr,TEXT("/Game/AstraMinecraft/Generated/Materials/M_Terrain.M_Terrain"));
 GlassMaterial=LoadObject<UMaterialInterface>(nullptr,TEXT("/Game/AstraMinecraft/Generated/Materials/M_Glass.M_Glass"));
 WaterMaterial=LoadObject<UMaterialInterface>(nullptr,TEXT("/Game/AstraMinecraft/Generated/Materials/M_Water.M_Water"));
 GlowMaterial=LoadObject<UMaterialInterface>(nullptr,TEXT("/Game/AstraMinecraft/Generated/Materials/M_Glow.M_Glow"));
 EntityMaterial=LoadObject<UMaterialInterface>(nullptr,TEXT("/Game/AstraMinecraft/Generated/Materials/M_Entity.M_Entity"));
 auto Cube=LoadObject<UStaticMesh>(nullptr,TEXT("/Engine/BasicShapes/Cube.Cube"));
 auto PM=LoadObject<UMaterialInterface>(nullptr,TEXT("/Game/AstraMinecraft/Generated/Materials/M_Particle.M_Particle"));
 ParticleMesh->SetStaticMesh(Cube); PickupMesh->SetStaticMesh(Cube);
 ParticleMesh->SetMaterial(0,PM?PM:EntityMaterial.Get()); PickupMesh->SetMaterial(0,PM?PM:EntityMaterial.Get());
 if(!FParse::Param(FCommandLine::Get(),TEXT("AstraFresh")) && !FParse::Param(FCommandLine::Get(),TEXT("AstraTest")))
 {
  LoadedSave=Cast<UAstraSave>(UGameplayStatics::LoadGameFromSlot(TEXT("AstraWorld"),0));
  if(LoadedSave)
  {
   Seed=LoadedSave->Seed; Dimension=LoadedSave->Dimension; TimeOfDay=LoadedSave->Time;
   bDragonDefeated=LoadedSave->bDragonDefeated; BedSpawn=LoadedSave->BedSpawn;
   for(const auto& E:LoadedSave->Edits) Changes.Add(Key(E.Cell,E.Dimension),E.Id);
   for(const auto& C:LoadedSave->Containers) Containers.Add(C.Key,C.Slots);
   EntityStates=LoadedSave->Entities;DropStates=LoadedSave->ItemDrops;
   for(int32 D:LoadedSave->PopulatedDimensions) PopulatedDimensions.Add(D);
  }
 }
 BuildLandmarks();
 UE_LOG(LogTemp,Display,TEXT("ASTRA: World ready. Seed=%d Dimension=%d Catalog=%d"),Seed,Dimension,Astra::Items().Num());
}
int32 AAstraWorld::Height(int32 X,int32 Y) const
{
 FIntPoint P(X,Y); if(const int32* H=HeightCache.Find(P)) return *H;
 int32 H=CalculateHeight(X,Y);HeightCache.Add(P,H);return H;
}
int32 AAstraWorld::CalculateHeight(int32 X,int32 Y) const
{
 if(Dimension==1)
  return FMath::Clamp(29+FMath::RoundToInt(Noise(X,Y,Seed+88,.013f)*13+Noise(X,Y,Seed,.048f)*5),18,62);
 if(Dimension==2)
 {
  const float R=FVector2D(X,Y).Size();
  if(R<66) return FMath::RoundToInt(48+Noise(X,Y,Seed,.025f)*7-FMath::Square(R/66)*9);
  if(R<130) return MinZ-1;
  float N=Noise(X,Y,Seed+822,.025f);
  return N>.13f?FMath::RoundToInt(42+N*22):MinZ-1;
 }
 const float Cont=Noise(X,Y,Seed,.0045f);
 const float Hill=Noise(X,Y,Seed+1,.014f);
 const float Detail=Noise(X,Y,Seed+3,.06f);
 const float Ridge=FMath::Max(0.f,Noise(X,Y,Seed+9,.008f)-.16f);
 float H=42+Cont*22+Hill*13+Detail*3+Ridge*72;
 // A naturally shaped safe meadow at spawn, descending to a visible river.
 const float Origin=FVector2D(X,Y).Size();
 if(Origin<20) H=FMath::Lerp(44.f,H,FMath::Clamp((Origin-8)/12,0.f,1.f));
 const float River=FMath::Abs(Noise(X,Y,Seed+17,.004f));
 if(Origin>28 && River<.032f) H=FMath::Min(H,28+River*170);
 return FMath::Clamp(FMath::RoundToInt(H),18,103);
}
FString AAstraWorld::Biome(int32 X,int32 Y) const
{
 FIntPoint P(X,Y);if(const FString* B=BiomeCache.Find(P)) return *B;
 FString B=CalculateBiome(X,Y);BiomeCache.Add(P,B);return B;
}
FString AAstraWorld::CalculateBiome(int32 X,int32 Y) const
{
 const float Warm=Noise(X,Y,Seed+23,.003f);
 const float Wet=Noise(X,Y,Seed+52,.004f);
 if(Dimension==2) return FVector2D(X,Y).Size()<120?TEXT("The End"):TEXT("End Highlands");
 if(Dimension==1)
 {
  if(Warm>.22) return TEXT("Crimson Forest");
  if(Warm<-.2) return TEXT("Warped Forest");
  if(Wet>.2) return TEXT("Soul Sand Valley");
  if(Wet<-.22) return TEXT("Basalt Deltas");
  return TEXT("Nether Wastes");
 }
 if(FVector2D(X,Y).Size()<42) return TEXT("Meadow");
 int32 H=Height(X,Y);
 if(H<30) return Warm<-.25?TEXT("Frozen Ocean"):TEXT("Ocean");
 if(H<33) return TEXT("Beach");
 if(H>73) return TEXT("Jagged Peaks");
 if(Warm<-.35) return Wet>0?TEXT("Snowy Taiga"):TEXT("Snowy Plains");
 if(Warm>.33) return Wet<-.1?TEXT("Desert"):(Wet>.23?TEXT("Jungle"):TEXT("Savanna"));
 if(Wet>.36) return Warm<0?TEXT("Cherry Grove"):TEXT("Swamp");
 if(Wet<-.35) return TEXT("Badlands");
 if(Warm<-.16) return TEXT("Taiga");
 if(Wet>.13) return TEXT("Forest");
 if(Wet<-.12) return TEXT("Birch Forest");
 return TEXT("Plains");
}
int32 AAstraWorld::NaturalBlock(FIntVector P) const
{
 if(P.Z<MinZ || P.Z>MaxZ) return 0;
 if(const int32* L=Landmarks.Find(P)) return *L;
 const int32 H=Height(P.X,P.Y);
 const uint32 R=Hash(P.X,P.Y,P.Z,Seed);
 if(Dimension==2)
 {
  if(H<MinZ) return 0;
  const float Thickness=FMath::Max(5.f,20-FVector2D(P.X,P.Y).Size()*.15f);
  return P.Z<=H && P.Z>=H-Thickness?B(TEXT("end_stone")):0;
 }
 if(P.Z==MinZ || (Dimension==1 && P.Z>=117)) return B(TEXT("bedrock"));
 if(Dimension==1)
 {
  if(P.Z>H && P.Z<86+Noise(P.X,P.Y,Seed+19,.04f)*14)
   return P.Z<25?B(TEXT("lava")):0;
  if(P.Z>=H-1 && P.Z<=H)
  {
   FString Bio=Biome(P.X,P.Y);
   if(Bio==TEXT("Soul Sand Valley")) return B(TEXT("soul_sand"));
   if(Bio==TEXT("Basalt Deltas")) return B(TEXT("basalt"));
   if(Bio==TEXT("Crimson Forest")) return B(TEXT("crimson_nylium"));
   if(Bio==TEXT("Warped Forest")) return B(TEXT("warped_nylium"));
  }
  if(R%230==0 && P.Z<5) return B(TEXT("ancient_debris"));
  if(R%60==0) return B(TEXT("nether_quartz_ore"));
  if(R%96==0) return B(TEXT("nether_gold_ore"));
  if(P.Z>82 && R%41==0) return B(TEXT("glowstone"));
  return B(TEXT("netherrack"));
 }
 if(P.Z>H) return P.Z<=31?B(TEXT("water")):0;
 if(P.Z<H-5 && P.Z>MinZ+2)
 {
  const float Cave=FMath::PerlinNoise3D(FVector(P.X*.045f+Seed*.01f,P.Y*.045f,P.Z*.063f));
  const float Tunnel=FMath::PerlinNoise3D(FVector(P.X*.021f,P.Y*.021f+Seed*.003f,P.Z*.04f));
  if(Cave>.45f || (FMath::Abs(Tunnel)<.045f && P.Z<20))
   return P.Z<-22?B(TEXT("lava")):0;
 }
 if(P.Z==H)
 {
  const FString Bio=Biome(P.X,P.Y);
  if(H<=33 || Bio==TEXT("Desert")) return B(TEXT("sand"));
  if(Bio==TEXT("Badlands")) return B(TEXT("red_sand"));
  if(Bio.Contains(TEXT("Snow")) || H>75) return B(TEXT("snow_block"));
  if(Bio==TEXT("Swamp")) return B(TEXT("mud"));
  return B(TEXT("grass"));
 }
 if(P.Z>H-4) return B(TEXT("dirt"));
 if(R%257==0 && P.Z<8) return B(TEXT("diamond_ore"));
 if(R%197==0 && P.Z<12) return B(TEXT("redstone_ore"));
 if(R%139==0 && P.Z<22) return B(TEXT("gold_ore"));
 if(R%211==0 && P.Z<25) return B(TEXT("lapis_ore"));
 if(R%67==0) return B(TEXT("iron_ore"));
 if(R%47==0 && P.Z>10) return B(TEXT("coal_ore"));
 if(R%73==0 && P.Z>15) return B(TEXT("copper_ore"));
 if(P.Z<-10 && Noise(P.X,P.Y,Seed+83,.04f)>.42f)
  return B(P.Z%5==0?TEXT("cinnabar"):TEXT("sulfur"));
 return B(P.Z<0?TEXT("deepslate"):TEXT("stone"));
}
int32 AAstraWorld::GetBlock(FIntVector P) const
{
 const FIntPoint C(FloorChunk(P.X),FloorChunk(P.Y));
 if(const auto* Chunk=Chunks.Find(C))
 {
  if(IsValid(*Chunk) && P.Z>=MinZ && P.Z<=MaxZ && (*Chunk)->Blocks.Num()==256*Depth)
   return (*Chunk)->Blocks[Index(P.X-C.X*16,P.Y-C.Y*16,P.Z)];
 }
 if(const int32* Change=Changes.Find(Key(P))) return *Change;
 return NaturalBlock(P);
}
void AAstraWorld::SetBlock(FIntVector P,int32 Id)
{
 if(P.Z<MinZ || P.Z>MaxZ || !Astra::Items().IsValidIndex(Id)) return;
 Changes.Add(Key(P),Id);
 if(Id==B(TEXT("redstone_block"))) RedstoneSources.Add(P); else RedstoneSources.Remove(P);
 if(Id==B(TEXT("beacon"))) BeaconBlocks.Add(P);else BeaconBlocks.Remove(P);

 FIntPoint C(FloorChunk(P.X),FloorChunk(P.Y));
 if(auto* Ch=Chunks.Find(C))
 {
  if((*Ch)->Blocks.Num()==256*Depth) (*Ch)->Blocks[Index(P.X-C.X*16,P.Y-C.Y*16,P.Z)]=uint16(Id);
  (*Ch)->bDirty=true;
 }
 for(const FIntVector& D:Dirs)
 {
  FIntPoint Neighbor(FloorChunk(P.X+D.X),FloorChunk(P.Y+D.Y));
  if(auto* Ch=Chunks.Find(Neighbor)) (*Ch)->bDirty=true;
 }
 if(Id==B(TEXT("wither_skeleton_skull")))
 {
  for(int Axis=0;Axis<2;Axis++) for(int Offset=-1;Offset<=1;Offset++)
  {
   FIntVector U=Axis==0?FIntVector(1,0,0):FIntVector(0,1,0);
   FIntVector SummonCenter=P+U*Offset;
   bool Shape=true;
   for(int I=-1;I<=1;I++)
   {
    FString Base=Astra::Def(GetBlock(SummonCenter+U*I-FIntVector(0,0,1))).Key;
    Shape &= GetBlock(SummonCenter+U*I)==B(TEXT("wither_skeleton_skull")) && (Base==TEXT("soul_sand")||Base==TEXT("soul_soil"));
   }
   FString Stem=Astra::Def(GetBlock(SummonCenter-FIntVector(0,0,2))).Key;
   Shape &= Stem==TEXT("soul_sand")||Stem==TEXT("soul_soil");
   if(Shape)
   {
    for(int I=-1;I<=1;I++) {SetBlock(SummonCenter+U*I,0);SetBlock(SummonCenter+U*I-FIntVector(0,0,1),0);}
    SetBlock(SummonCenter-FIntVector(0,0,2),0);
    SpawnMob(TEXT("wither"),Astra::Center(SummonCenter)+FVector(0,0,100));
    Effect(Astra::Center(SummonCenter),FLinearColor(.12f,.3f,.3f),60,450);
    return;
   }
  }
 }
 if(Astra::Def(Id).bFluid) FluidAge.FindOrAdd(P)=0; else FluidAge.Remove(P);
 if(Astra::Def(Id).Key.Contains(TEXT("crop")) || Astra::Def(Id).Key.Contains(TEXT("sapling")))
  CropAge.FindOrAdd(P)=0;
}
void AAstraWorld::GenerateChunk(AAstraChunk* Ch)
{
 Ch->Blocks.SetNumUninitialized(256*Depth);
 const int32 BX=Ch->Coord.X*16,BY=Ch->Coord.Y*16;
 for(int32 Y=0;Y<16;Y++) for(int32 X=0;X<16;X++)
  for(int32 Z=MinZ;Z<=MaxZ;Z++) Ch->Blocks[Index(X,Y,Z)]=uint16(NaturalBlock({BX+X,BY+Y,Z}));
 auto Put=[&](int32 X,int32 Y,int32 Z,int32 Id)
 {
  if(X>=BX && X<BX+16 && Y>=BY && Y<BY+16 && Z>=MinZ && Z<=MaxZ)
  {
   int32& Dummy=Id;
   if(!Landmarks.Contains({X,Y,Z})) Ch->Blocks[Index(X-BX,Y-BY,Z)]=uint16(Dummy);
  }
 };
 // Anchor trees independently of chunk order, including crowns across boundaries.
 for(int32 Y=BY-4;Y<BY+20;Y++) for(int32 X=BX-4;X<BX+20;X++)
 {
  if(Dimension==2)
  {
   if(FVector2D(X,Y).Size()>130 && Hash(X,Y,0,Seed)%173==0)
    for(int32 I=1;I<5;I++) Put(X,Y,Height(X,Y)+I,B(TEXT("chorus_plant")));
   continue;
  }
  FString Bio=Biome(X,Y);
  uint32 R=Hash(X,Y,1,Seed);
  int32 H=Height(X,Y);
  if(Dimension==0 && (H<=33 || H>75 || FVector2D(X,Y).Size()<18)) continue;
  int32 Density=Bio.Contains(TEXT("Forest"))||Bio.Contains(TEXT("Taiga"))||Bio==TEXT("Jungle")?38:Bio==TEXT("Cherry Grove")?48:210;
  if(Dimension==1 && !Bio.Contains(TEXT("Forest"))) continue;
  if(Bio==TEXT("Desert") || Bio==TEXT("Badlands"))
  { if(R%211==0) for(int32 I=1;I<=3;I++) Put(X,Y,H+I,B(TEXT("cactus"))); continue; }
  if(R%Density==0)
  {
   FString Wood=Bio==TEXT("Birch Forest")?TEXT("birch"):Bio.Contains(TEXT("Taiga"))?TEXT("spruce"):Bio==TEXT("Cherry Grove")?TEXT("cherry"):Bio==TEXT("Savanna")?TEXT("acacia"):Bio==TEXT("Jungle")?TEXT("jungle"):TEXT("oak");
   if(Dimension==1) Wood=Bio==TEXT("Crimson Forest")?TEXT("crimson"):TEXT("warped");
   int32 Trunk=4+R%3;
   for(int32 I=1;I<=Trunk;I++) Put(X,Y,H+I,Astra::Find(Wood+TEXT("_log")));
   for(int32 Z=-1;Z<=2;Z++) for(int32 V=-2;V<=2;V++) for(int32 U=-2;U<=2;U++)
   {
    if(FMath::Abs(U)+FMath::Abs(V)>3 || (Z==2 && FMath::Abs(U)+FMath::Abs(V)>1)) continue;
    if(U==0&&V==0&&Z<1) continue;
    Put(X+U,Y+V,H+Trunk+Z,Astra::Find(Wood+TEXT("_leaves")));
   }
  }
  else if(Dimension==0 && R%59==0)
   Put(X,Y,H+1,B(R%2?TEXT("poppy"):TEXT("dandelion")));
 }
 for(int32 Y=0;Y<16;Y++) for(int32 X=0;X<16;X++) for(int32 Z=MinZ;Z<=MaxZ;Z++)
 {
  FIntVector P(BX+X,BY+Y,Z);
  if(const int32* Edit=Changes.Find(Key(P))) Ch->Blocks[Index(X,Y,Z)]=uint16(*Edit);
  const int Id=Ch->Blocks[Index(X,Y,Z)];
  if(Id==B(TEXT("redstone_block"))) RedstoneSources.Add(P);
  if(Id==B(TEXT("beacon"))) BeaconBlocks.Add(P);
  if(Containers.Contains(TEXT("power:")+Key(P))) PowerSources.Add(P);
 }
 Ch->bDirty=true;
}
void AAstraWorld::BuildChunk(AAstraChunk* Ch)
{
 struct FSection { TArray<FVector> V,N; TArray<int32> I; TArray<FVector2D> UV; TArray<FLinearColor> C; TArray<FProcMeshTangent> T; };
 FSection Sections[5];
 const FVector Corners[8]={{0,0,0},{1,0,0},{1,1,0},{0,1,0},{0,0,1},{1,0,1},{1,1,1},{0,1,1}};
 const int32 Face[6][4]={{1,2,6,5},{3,0,4,7},{2,3,7,6},{0,1,5,4},{4,5,6,7},{3,2,1,0}};
 const FVector2D UVs[4]={{0,1},{1,1},{1,0},{0,0}};
 const int32 BX=Ch->Coord.X*16,BY=Ch->Coord.Y*16;
 for(int32 Z=MinZ;Z<=MaxZ;Z++) for(int32 Y=0;Y<16;Y++) for(int32 X=0;X<16;X++)
 {
  int32 Id=Ch->Blocks[Index(X,Y,Z)]; if(Id==0) continue;
  const auto& Def=Astra::Def(Id);
  int32 Section=Def.bFluid?(Def.Emission>0?3:1):Def.Key.Contains(TEXT("glass"))?4:Def.Emission>0?(Def.bSolid?2:3):0;
  if(Def.Key==TEXT("redstone_lamp")&&PoweredCells.Contains({BX+X,BY+Y,Z})) Section=2;
  auto& S=Sections[Section];
  FVector Low(0,0,0),High(1,1,1);
  bool Shaped=false;
  if(Def.Key.Contains(TEXT("slab"))||Def.Key.Contains(TEXT("stairs"))) { High.Z=.5f; Shaped=true; }
  if(Def.Key.Contains(TEXT("torch"))) { Low=FVector(.43,.43,0);High=FVector(.57,.57,.72); Shaped=true; }
  if(Def.Key==TEXT("lever")) {Low=FVector(.36,.36,0);High=FVector(.64,.64,.7);Shaped=true;}
  if(Def.Key.Contains(TEXT("button"))) {Low=FVector(.28,.28,0);High=FVector(.72,.72,.15);Shaped=true;}
  if(Def.Key.Contains(TEXT("fence"))) { Low=FVector(.3,.3,0);High=FVector(.7,.7,1); Shaped=true; }
  if(Def.Key.Contains(TEXT("chest"))) { Low=FVector(.05,.05,0);High=FVector(.95,.95,.9); Shaped=true; }
  if(Def.Key==TEXT("bed")) { High.Z=.55; Shaped=true; }
  if(Def.Use==TEXT("door"))
  { if(Containers.Contains(TEXT("open:")+Key({BX+X,BY+Y,Z}))) High.Y=.12; else High.X=.12; Shaped=true; }
  if(Def.Key==TEXT("redstone_wire")||Def.Key==TEXT("rail")||Def.Key.Contains(TEXT("pressure_plate")))
   { High.Z=.045; Shaped=true; }
  if(!Def.bSolid && !Def.bFluid && Def.Emission<=0)
   { Low=FVector(.3,.3,0);High=FVector(.7,.7,.65); Shaped=true; }
  if(Def.Key==TEXT("nether_portal")) { Low.Y=.42; High.Y=.58; Shaped=true; }
  if(Def.Key==TEXT("end_portal")) { High.Z=.12; Shaped=true; }
  if(Def.bFluid && GetBlock({BX+X,BY+Y,Z+1})!=Id) { High.Z=.86; Shaped=true; }
  for(int32 F=0;F<6;F++)
  {
   FIntVector NP=FIntVector(BX+X,BY+Y,Z)+Dirs[F];
   int32 NX=X+Dirs[F].X,NY=Y+Dirs[F].Y,NZ=Z+Dirs[F].Z;
   int32 Other=(NX>=0&&NX<16&&NY>=0&&NY<16&&NZ>=MinZ&&NZ<=MaxZ)?Ch->Blocks[Index(NX,NY,NZ)]:GetBlock(NP);
   const auto& OD=Astra::Def(Other);
   if(!Shaped && Other!=0 && (!OD.bTransparent && OD.bSolid)) continue;
   if(Other==Id && (Def.bTransparent || Def.bFluid) && F!=4) continue;
   int32 Tile=F==4?Def.TileTop:F==5?Def.TileBottom:Def.TileSide;
   FVector2D TileOrigin(Tile%Astra::AtlasColumns,Tile/Astra::AtlasColumns);
   const int32 Start=S.V.Num();
   for(int32 J=0;J<4;J++)
   {
    FVector P=Low+Corners[Face[F][J]]*(High-Low);
    S.V.Add((FVector(X,Y,Z)+P)*100);
    S.N.Add(FVector(Dirs[F]));
    S.UV.Add((TileOrigin+UVs[J]*.96+FVector2D(.02,.02))/Astra::AtlasColumns);
    S.C.Add(FLinearColor::White);
    S.T.Add(FProcMeshTangent(F==0||F==1?FVector(0,1,0):FVector(1,0,0),false));
   }
   S.I.Append({Start,Start+2,Start+1,Start,Start+3,Start+2});
  }
  auto DetailBox=[&](FVector A,FVector C,int32 Tile)
  {
   FVector2D Origin(Tile%Astra::AtlasColumns,Tile/Astra::AtlasColumns);
   for(int F=0;F<6;F++)
   {
    int Start=S.V.Num();
    for(int J=0;J<4;J++)
    {
     S.V.Add((FVector(X,Y,Z)+A+Corners[Face[F][J]]*(C-A))*100.f);
     S.N.Add(FVector(Dirs[F]));S.UV.Add((Origin+UVs[J]*.96+FVector2D(.02,.02))/Astra::AtlasColumns);
     S.C.Add(FLinearColor::White);S.T.Add(FProcMeshTangent(F==0||F==1?FVector(0,1,0):FVector(1,0,0),false));
    }
    S.I.Append({Start,Start+2,Start+1,Start,Start+3,Start+2});
   }
  };
  if(Def.Key.Contains(TEXT("stairs"))) DetailBox(FVector(.5,0,.5),FVector(1,1,1),Def.TileSide);
  if(Def.Key.Contains(TEXT("fence"))&&!Def.Key.Contains(TEXT("gate")))
  {
   for(float RailZ:{.38f,.76f})
   {
    if(GetBlock({BX+X+1,BY+Y,Z})||GetBlock({BX+X-1,BY+Y,Z})) DetailBox(FVector(0,.41,RailZ),FVector(1,.59,RailZ+.13),Def.TileSide);
    if(GetBlock({BX+X,BY+Y+1,Z})||GetBlock({BX+X,BY+Y-1,Z})) DetailBox(FVector(.41,0,RailZ),FVector(.59,1,RailZ+.13),Def.TileSide);
   }
  }
  if(Def.Key.Contains(TEXT("chest"))) DetailBox(FVector(.4,-.01,.49),FVector(.6,.06,.74),Astra::Def(B(TEXT("iron_block"))).TileSide);
  if(Def.Key==TEXT("bed")) DetailBox(FVector(.12,.68,.55),FVector(.88,.97,.68),Astra::Def(B(TEXT("snow_block"))).TileSide);
 }
 Ch->Mesh->ClearAllMeshSections();
 for(int32 I=0;I<5;I++)
 {
  auto& S=Sections[I];
  if(S.V.Num()) Ch->Mesh->CreateMeshSection_LinearColor(I,S.V,S.I,S.N,S.UV,S.C,S.T,I==0||I==2||I==4,false);
  Ch->Mesh->SetMaterial(I,I==0?TerrainMaterial.Get():I==4?GlassMaterial.Get():I==1?WaterMaterial.Get():GlowMaterial.Get());
 }
 Ch->bDirty=false;
}
void AAstraWorld::Stream(FVector Player,bool Immediate)
{
 if(HeightCache.Num()>200000) {HeightCache.Empty();BiomeCache.Empty();}
 FIntVector P=Astra::Cell(Player);
 FIntPoint Center(FloorChunk(P.X),FloorChunk(P.Y));
 TArray<FIntPoint> Needed;
 int32 Radius=Immediate?1:RenderDistance;
 for(int32 Y=-Radius;Y<=Radius;Y++) for(int32 X=-Radius;X<=Radius;X++)
 {
  if(X*X+Y*Y>Radius*Radius+2) continue;
  FIntPoint C=Center+FIntPoint(X,Y);
  if(!Chunks.Contains(C)) Needed.Add(C);
 }
 Needed.Sort([Center](const FIntPoint& A,const FIntPoint& C) {return (A-Center).SizeSquared()<(C-Center).SizeSquared();});
 const int32 Count=Immediate?Needed.Num():FMath::Min(Needed.Num(),1);
 for(int32 I=0;I<Count;I++)
 {
  FIntPoint C=Needed[I];
  AAstraChunk* Ch=GetWorld()->SpawnActor<AAstraChunk>(FVector(C.X*1600,C.Y*1600,0),FRotator::ZeroRotator);
  Ch->Coord=C; Chunks.Add(C,Ch); GenerateChunk(Ch);
  if(Immediate) { Ch->Mesh->bUseAsyncCooking=false; BuildChunk(Ch); Ch->Mesh->bUseAsyncCooking=true; }
  for(const FIntVector& D:Dirs) if(auto* Neighbor=Chunks.Find(C+FIntPoint(D.X,D.Y))) (*Neighbor)->bDirty=true;
 }
 TArray<FIntPoint> Remove;
 for(auto& Pair:Chunks)
  if(FMath::Abs(Pair.Key.X-Center.X)>RenderDistance+2 || FMath::Abs(Pair.Key.Y-Center.Y)>RenderDistance+2) Remove.Add(Pair.Key);
 for(auto C:Remove) { Chunks[C]->Destroy(); Chunks.Remove(C); }
 int32 Budget=Immediate?100:2;
 for(auto& Pair:Chunks) if(Pair.Value->bDirty && Budget-->0) BuildChunk(Pair.Value);
}
FVector AAstraWorld::SafeSpawn(FVector Near) const
{
 FIntVector P=Astra::Cell(Near);
 if(Dimension==2 && FVector2D(P.X,P.Y).Size()>65 && FVector2D(P.X,P.Y).Size()<130) P=FIntVector(0,0,0);
 int32 H=Height(P.X,P.Y);
 if(H<MinZ) { P=FIntVector(0,0,0);H=Height(0,0); }
 for(int32 Z=FMath::Min(MaxZ-3,H+8);Z>=MinZ;Z--)
 {
  int32 Id=GetBlock({P.X,P.Y,Z});
  if(Astra::Def(Id).bSolid && Id!=0 && GetBlock({P.X,P.Y,Z+1})==0 && GetBlock({P.X,P.Y,Z+2})==0)
   return FVector(P.X*100+50,P.Y*100+50,(Z+1)*100+96);
 }
 return FVector(P.X*100+50,P.Y*100+50,(H+2)*100+96);
}
bool AAstraWorld::Trace(FVector Start,FVector Direction,float Reach,FIntVector& Hit,FIntVector& Adjacent) const
{
 Direction.Normalize();
 FIntVector Last=Astra::Cell(Start);
 for(float T=0;T<=Reach;T+=3.f)
 {
  FIntVector P=Astra::Cell(Start+Direction*T);
  int32 Id=GetBlock(P);
  if(Id && !Astra::Def(Id).bFluid && Astra::Def(Id).Key!=TEXT("nether_portal"))
  { Hit=P; Adjacent=Last; return true; }
  Last=P;
 }
 return false;
}


FIntVector AAstraWorld::Stronghold() const { return FIntVector(82,36,18); }
void AAstraWorld::BuildLandmarks()
{
 Landmarks.Empty();
 auto Put=[&](int X,int Y,int Z,const FString& K) { Landmarks.Add({X,Y,Z},Astra::Find(K)); };
 auto Box=[&](FIntVector A,FIntVector C,const FString& K)
 { for(int Z=A.Z;Z<=C.Z;Z++) for(int Y=A.Y;Y<=C.Y;Y++) for(int X=A.X;X<=C.X;X++) Put(X,Y,Z,K); };
 if(Dimension==0)
 {
  const FIntPoint Houses[]={{24,-4},{36,10},{24,23}};
  for(int N=0;N<3;N++)
  {
   int X=Houses[N].X,Y=Houses[N].Y,Z=Height(X,Y)+1;
   Box({X-1,Y-1,Z-4},{X+7,Y+7,Z-1},TEXT("cobblestone"));
   Box({X,Y,Z},{X+6,Y+6,Z+4},TEXT("oak_planks"));
   Box({X+1,Y+1,Z},{X+5,Y+5,Z+3},TEXT("air"));
   for(int DX:{0,6}) for(int DY:{0,6}) Box({X+DX,Y+DY,Z},{X+DX,Y+DY,Z+4},TEXT("oak_log"));
   Box({X,Y+2,Z+1},{X,Y+4,Z+2},TEXT("glass"));
   Box({X+6,Y+2,Z+1},{X+6,Y+4,Z+2},TEXT("glass"));
   Box({X+2,Y,Z},{X+3,Y,Z+2},TEXT("air"));
   for(int R=0;R<4;R++) Box({X-1+R,Y-1,Z+4+R},{X+7-R,Y+7,Z+4+R},TEXT("spruce_planks"));
   Put(X+1,Y+4,Z,TEXT("bed")); Put(X+1,Y+5,Z,TEXT("bed"));
   Put(X+5,Y+5,Z,TEXT("chest")); Put(X+4,Y+5,Z,TEXT("crafting_table"));
   Put(X+5,Y+4,Z,TEXT("furnace")); Put(X+1,Y+1,Z+2,TEXT("torch"));
   auto& Loot=Container({X+5,Y+5,Z});
   if(Loot[0].IsEmpty() && !LoadedSave)
   {
    Loot[0]=FAstraStack(B(TEXT("bread")),5); Loot[1]=FAstraStack(B(TEXT("iron_ingot")),3);
    Loot[2]=FAstraStack(B(TEXT("coal")),5); Loot[3]=FAstraStack(B(TEXT("wheat_seeds")),6);
   }
  }
  for(int X=16;X<43;X++) for(int Y=6;Y<10;Y++)
   Put(X,Y,Height(X,Y),TEXT("dirt_path"));
  int FZ=Height(15,17);
  Box({11,14,FZ},{19,22,FZ},TEXT("farmland"));
  Box({15,14,FZ},{15,22,FZ},TEXT("water"));
  for(int X=11;X<=19;X++) for(int Y=14;Y<=22;Y++) if(X!=15) Put(X,Y,FZ+1,TEXT("wheat_crop"));
  int PZ=Height(12,-14);
  Box({10,-16,PZ},{17,-12,PZ},TEXT("stone_bricks"));
  for(int X=0;X<4;X++) for(int Z=0;Z<5;Z++)
   Put(12+X,-14,PZ+1+Z,(X==0||X==3||Z==0||Z==4)?TEXT("obsidian"):TEXT("air"));
  Put(10,-14,PZ+1,TEXT("chest"));
  auto& PortalLoot=Container({10,-14,PZ+1});
  if(PortalLoot[0].IsEmpty() && !LoadedSave) { PortalLoot[0]=FAstraStack(B(TEXT("flint_and_steel"))); PortalLoot[1]=FAstraStack(B(TEXT("gold_ingot")),4); }
  auto S=Stronghold();
  Box(S+FIntVector(-8,-8,-2),S+FIntVector(8,8,6),TEXT("stone_bricks"));
  Box(S+FIntVector(-7,-7,0),S+FIntVector(7,7,5),TEXT("air"));
  for(int X=-2;X<=2;X++) for(int Y=-2;Y<=2;Y++)
  {
   bool Edge=(FMath::Abs(X)==2) != (FMath::Abs(Y)==2);
   if(Edge) Put(S.X+X,S.Y+Y,S.Z,TEXT("end_portal_frame"));
   else if(FMath::Abs(X)<2 && FMath::Abs(Y)<2) Put(S.X+X,S.Y+Y,S.Z-1,TEXT("lava"));
  }
  for(int D=-6;D<=6;D+=4) { Put(S.X+D,S.Y-6,S.Z+2,TEXT("torch")); Put(S.X+D,S.Y+6,S.Z+2,TEXT("bookshelf")); }
  // Walkable rising stair corridor to the surface.
  for(int I=0;I<36;I++)
  {
   int Z=S.Z+I, X=S.X-8-I;
   Box({X,S.Y-1,Z},{X,S.Y+1,Z+3},TEXT("air"));
   Box({X,S.Y-1,Z-1},{X,S.Y+1,Z-1},TEXT("stone_bricks"));
  }
  Box({-39,12,12},{-8,18,17},TEXT("air"));
  for(int X=-38;X<-8;X+=5)
  {
   Box({X,12,12},{X,12,17},TEXT("oak_log")); Box({X,18,12},{X,18,17},TEXT("oak_log"));
   Box({X,12,17},{X,18,17},TEXT("oak_planks")); Put(X,15,12,TEXT("rail"));
   Put(X,13,15,TEXT("torch"));
  }
  Put(-36,16,12,TEXT("chest"));
 }
 else if(Dimension==1)
 {
  const int Z=47;
  Box({10,-5,Z-3},{43,1,Z-1},TEXT("nether_bricks"));
  Box({24,-16,Z-3},{30,18,Z-1},TEXT("nether_bricks"));
  Box({9,-6,Z},{44,2,Z+6},TEXT("air"));
  Box({23,-17,Z},{31,19,Z+6},TEXT("air"));
  for(int X=10;X<44;X+=6)
  {
   Box({X,-5,27},{X+2,-3,Z+2},TEXT("nether_bricks"));
   Box({X,0,27},{X+2,1,Z+2},TEXT("nether_bricks"));
  }
  Box({21,13,Z-1},{33,23,Z-1},TEXT("nether_bricks"));
  Box({21,13,Z},{33,23,Z+7},TEXT("air"));
  Put(27,19,Z,TEXT("spawner"));
  Put(24,20,Z,TEXT("chest"));
  auto& Loot=Container({24,20,Z});
  if(Loot[0].IsEmpty() && !LoadedSave) {Loot[0]=FAstraStack(B(TEXT("nether_wart")),8); Loot[1]=FAstraStack(B(TEXT("gold_ingot")),6);Loot[2]=FAstraStack(B(TEXT("netherite_upgrade_template")),1);}
  for(int X=-32;X<-13;X++) for(int Y=18;Y<35;Y++)
  {
   int H=37+((X+Y)%7==0?5:0);
   for(int ZZ=28;ZZ<=H;ZZ++) Put(X,Y,ZZ,TEXT("blackstone"));
  }
  Box({-29,22,38},{-17,31,45},TEXT("air")); Put(-23,27,38,TEXT("chest"));
 }
 else
 {
  for(int I=0;I<8;I++)
  {
   double A=I*UE_PI/4; int X=FMath::RoundToInt(FMath::Cos(A)*36),Y=FMath::RoundToInt(FMath::Sin(A)*36);
   int Top=65+(I%3)*5;
   for(int DX=-2;DX<=2;DX++) for(int DY=-2;DY<=2;DY++) if(DX*DX+DY*DY<=5)
    Box({X+DX,Y+DY,30},{X+DX,Y+DY,Top},TEXT("obsidian"));
   Put(X,Y,Top+1,TEXT("bedrock"));
  }
  int Z=Height(0,0)+1;
  Box({-3,-3,Z-1},{3,3,Z-1},TEXT("bedrock"));
  for(int X=-2;X<=2;X++) for(int Y=-2;Y<=2;Y++)
   Put(X,Y,Z,(FMath::Abs(X)==2||FMath::Abs(Y)==2)?TEXT("bedrock"):(bDragonDefeated?TEXT("end_portal"):TEXT("air")));
  Box({0,0,Z},{0,0,Z+3},TEXT("bedrock"));
  Box({-3,-28,45},{3,-22,45},TEXT("obsidian"));
  Box({-3,-28,46},{3,-22,50},TEXT("air"));
  // Outer island city, reachable with flight or gateway after victory.
  Box({172,-8,43},{188,8,43},TEXT("end_stone"));
  for(int Tier=0;Tier<4;Tier++)
  {
   int ZZ=44+Tier*8;
   Box({177,-4,ZZ},{183,4,ZZ+7},TEXT("purpur"));
   Box({178,-3,ZZ+1},{182,3,ZZ+6},TEXT("air"));
   Box({175,-6,ZZ+7},{185,6,ZZ+7},TEXT("purpur"));
   Box({179,-4,ZZ+2},{181,-4,ZZ+4},TEXT("glass"));
  }
  Put(180,0,69,TEXT("chest"));
  auto& Loot=Container({180,0,69});
  if(Loot[0].IsEmpty()&&!LoadedSave) {Loot[0]=FAstraStack(B(TEXT("elytra")));Loot[1]=FAstraStack(B(TEXT("diamond")),8);}
 }
}
bool AAstraWorld::IgnitePortal(FIntVector Near)
{
 for(int Axis=0;Axis<2;Axis++)
 {
  FIntVector U=Axis==0?FIntVector(1,0,0):FIntVector(0,1,0);
  FIntVector V=Axis==0?FIntVector(0,1,0):FIntVector(1,0,0);
  for(int Along=-4;Along<=1;Along++) for(int Side=-1;Side<=1;Side++) for(int Down=-4;Down<=1;Down++)
  {
   FIntVector O=Near+U*Along+V*Side+FIntVector(0,0,Down);
   bool Valid=true;
   for(int X=0;X<4 && Valid;X++) for(int Z=0;Z<5;Z++)
   {
    bool Corner=(X==0||X==3)&&(Z==0||Z==4); if(Corner) continue;
    bool Edge=X==0||X==3||Z==0||Z==4;
    int Id=GetBlock(O+U*X+FIntVector(0,0,Z));
    if(Edge && Id!=B(TEXT("obsidian"))) {Valid=false;break;}
    if(!Edge && Id!=0 && Id!=B(TEXT("nether_portal"))) {Valid=false;break;}
   }
   if(!Valid) continue;
   for(int X=1;X<=2;X++) for(int Z=1;Z<=3;Z++) SetBlock(O+U*X+FIntVector(0,0,Z),B(TEXT("nether_portal")));
   Effect(Astra::Center(O+U+FIntVector(0,0,2)),FLinearColor(.65,.08,1),35,230);
   Sound(TEXT("portal"),Astra::Center(O));
   return true;
  }
 }
 return false;
}
bool AAstraWorld::ActivateEndFrame(FIntVector Cell)
{
 if(GetBlock(Cell)!=B(TEXT("end_portal_frame"))) return false;
 // State is persisted separately from the block and supports player-built rings.
 FString Filled=TEXT("eye:")+Key(Cell);
 if(Containers.Contains(Filled)) return false;
 Containers.Add(Filled,{FAstraStack(B(TEXT("ender_eye")))});
 Effect(Astra::Center(Cell),FLinearColor(.1,1,.65),12,90);
 for(int DX=-2;DX<=2;DX++) for(int DY=-2;DY<=2;DY++)
 {
  FIntVector C=Cell+FIntVector(DX,DY,0);
  bool Valid=true;
  for(int X=-2;X<=2 && Valid;X++) for(int Y=-2;Y<=2;Y++)
  {
   if((FMath::Abs(X)==2)==(FMath::Abs(Y)==2)) continue;
   FIntVector F=C+FIntVector(X,Y,0);
   if(GetBlock(F)!=B(TEXT("end_portal_frame"))||!Containers.Contains(TEXT("eye:")+Key(F))) {Valid=false;break;}
  }
  if(Valid)
  {
   for(int X=-1;X<=1;X++) for(int Y=-1;Y<=1;Y++) SetBlock(C+FIntVector(X,Y,0),B(TEXT("end_portal")));
   Sound(TEXT("portal"),Astra::Center(C)); return true;
  }
 }
 return true;
}
void AAstraWorld::Travel(int32 NewDimension,AAstraCharacter* Player)
{
 if(!Player || NewDimension==Dimension || NewDimension<0||NewDimension>2) return;
 if(IsValid(Player->Vehicle)) Player->Vehicle->Dismount();
 FVector Target=Player->GetActorLocation(); int Old=Dimension;
 if(Old==0&&NewDimension==1) {Target.X/=8;Target.Y/=8;}
 if(Old==1&&NewDimension==0) {Target.X*=8;Target.Y*=8;}
 if(NewDimension==2) Target=FVector(0,-2500,4800);
 if(Old==2&&NewDimension==0) Target=FVector::ZeroVector;
 SnapshotEntities();
 ClearMobs();
 for(auto& C:Chunks) C.Value->Destroy(); Chunks.Empty();
 Drops.Empty(); Particles.Empty(); Fuses.Empty(); FluidAge.Empty(); CropAge.Empty(); PowerSources.Empty(); RedstoneSources.Empty(); PoweredCells.Empty(); BeaconBlocks.Empty();SwitchExpiry.Empty();
 Dimension=NewDimension;HeightCache.Empty();BiomeCache.Empty(); BuildLandmarks(); Stream(Target,true);
 if(NewDimension==2) Player->SetActorLocation(FVector(50,-2450,4796),false,nullptr,ETeleportType::TeleportPhysics);
 else
 {
  FVector Spawn=SafeSpawn(Target); FIntVector P=Astra::Cell(Spawn);
  // A safe paired arrival frame and a nonflammable landing apron.
  int Z=FMath::FloorToInt((Spawn.Z-96)/100)-1;
  for(int X=-2;X<=6;X++) for(int Y=-2;Y<=2;Y++)
  {
   SetBlock({P.X+X,P.Y+Y,Z},B(TEXT("obsidian")));
   for(int H=1;H<=4;H++) SetBlock({P.X+X,P.Y+Y,Z+H},0);
  }
  for(int X=0;X<4;X++) for(int H=0;H<5;H++)
   SetBlock({P.X+3+X,P.Y,Z+H+1},B(X==0||X==3||H==0||H==4?TEXT("obsidian"):TEXT("nether_portal")));
  for(auto& C:Chunks) if(C.Value->bDirty) {C.Value->Mesh->bUseAsyncCooking=false;BuildChunk(C.Value);C.Value->Mesh->bUseAsyncCooking=true;}
  Player->SetActorLocation(FVector(P.X*100+50,P.Y*100+50,(Z+1)*100+96),false,nullptr,ETeleportType::TeleportPhysics);
 }
 Player->GetCharacterMovement()->StopMovementImmediately();
 PortalCooldown=5; PortalDwell=0; bInitialSpawn=false; SpawnTimer=0;
 UpdateSky();
 Player->Notify(Dimension==1?TEXT("THE NETHER  |  Coordinates scaled 1:8"):Dimension==2?TEXT("THE END  |  Destroy the crystals, then the dragon"):TEXT("OVERWORLD"));
 UE_LOG(LogTemp,Display,TEXT("ASTRA: Dimension travel %d -> %d"),Old,Dimension);
}
void AAstraWorld::PrimeTNT(FIntVector Cell)
{
 if(GetBlock(Cell)!=B(TEXT("tnt"))) return;
 for(const auto& F:Fuses) if(F.Cell==Cell) return;
 Fuses.Add({Cell,3.5f}); Sound(TEXT("fuse"),Astra::Center(Cell));
}
void AAstraWorld::Explode(FVector Position,float Radius,float Damage)
{
 Radius=FMath::Clamp(Radius,.1f,12.f);
 FIntVector C=Astra::Cell(Position);
 int R=FMath::CeilToInt(Radius);
 for(int Z=-R;Z<=R;Z++) for(int Y=-R;Y<=R;Y++) for(int X=-R;X<=R;X++)
 {
  float Dist=FVector(X,Y,Z).Size(); if(Dist>Radius) continue;
  FIntVector P=C+FIntVector(X,Y,Z); int Id=GetBlock(P);
  if(Id==B(TEXT("tnt"))) {PrimeTNT(P);continue;}
  const auto& D=Astra::Def(Id);
  if(Id && D.BlastResistance<40 && Dist<Radius*(.78f+(Hash(P.X,P.Y,P.Z,Seed)%100)*.0022f))
   SetBlock(P,0);
 }
 const TArray<TObjectPtr<AAstraMob>> ExplosionTargets=Mobs;
 for(AAstraMob* M:ExplosionTargets) if(IsValid(M))
 {
  FVector Delta=M->GetActorLocation()-Position;
  float D=Delta.Size()/100;
  if(D<Radius*2) M->Hit(Damage*(1-D/(Radius*2)),Delta.GetSafeNormal());
 }
 if(auto* P=Cast<AAstraCharacter>(UGameplayStatics::GetPlayerCharacter(this,0)))
 {
  FVector Delta=P->GetActorLocation()-Position; float D=Delta.Size()/100;
  if(D<Radius*2) {P->DamagePlayer(Damage*(1-D/(Radius*2)));P->LaunchCharacter(Delta.GetSafeNormal()*450+FVector(0,0,200),true,true);}
 }
 Effect(Position,FLinearColor(1,.38,.05),80,Radius*200);
 Sound(TEXT("explosion"),Position,1.4);
}
void AAstraWorld::Effect(FVector Position,FLinearColor Color,int32 Count,float Strength)
{
 Count=FMath::Min(Count,512-Particles.Num());
 for(int I=0;I<Count;I++) Particles.Add({Position,FMath::VRand()*FMath::FRandRange(.1f,1.f)*Strength,Color,FMath::FRandRange(.3f,1.5f)});
}
void AAstraWorld::Sound(FString Name,FVector Position,float Volume)
{
 const FString Path=TEXT("/Game/AstraMinecraft/Generated/Audio/S_")+Name+TEXT(".S_")+Name;
 if(auto* S=LoadObject<USoundWave>(nullptr,*Path)) UGameplayStatics::PlaySoundAtLocation(this,S,Position,Volume,FMath::FRandRange(.92f,1.08f));
}
void AAstraWorld::Drop(FVector Position,FAstraStack Stack)
{
 if(Stack.IsEmpty()) return;
 for(auto& D:Drops) if(D.Stack.Id==Stack.Id && FVector::DistSquared(D.Position,Position)<22500 && D.Stack.Count+Stack.Count<=Astra::Def(Stack.Id).StackSize)
 {D.Stack.Count+=Stack.Count;return;}
 if(Drops.Num()<200) Drops.Add({Position,Stack,300.f});
}
AAstraMob* AAstraWorld::SpawnMob(FString MobKey,FVector Position)
{
 Mobs.RemoveAll([](const auto& M){return !IsValid(M);});
 if(Mobs.Num()>=72) return nullptr;
 auto* M=GetWorld()->SpawnActor<AAstraMob>(Position,FRotator::ZeroRotator);
 if(M) {M->Init(MobKey,this); Mobs.Add(M);}
 return M;
}
void AAstraWorld::ClearMobs()
{
 for(AAstraMob* M:Mobs) if(IsValid(M)) M->Destroy();
 Mobs.Empty();
}
int32 AAstraWorld::EntityCount() const {return Mobs.Num()+Drops.Num();}
void AAstraWorld::DragonDefeated()
{
 if(bDragonDefeated) return;
 bDragonDefeated=true;
 int Z=Height(0,0)+1;
 for(int X=-1;X<=1;X++) for(int Y=-1;Y<=1;Y++) SetBlock({X,Y,Z},B(TEXT("end_portal")));
 SetBlock({12,0,Height(12,0)+1},B(TEXT("end_gateway")));
 Effect(FVector(0,0,(Z+5)*100),FLinearColor(.8,.1,1),180,1300);
 if(auto* P=Cast<AAstraCharacter>(UGameplayStatics::GetPlayerCharacter(this,0))) {P->XP+=100;P->Notify(TEXT("FREE THE END  |  Exit portal and outer-island gateway opened"));}
 Save();
}
TArray<FAstraStack>& AAstraWorld::Container(FIntVector Cell,int32 Size)
{
 auto& C=Containers.FindOrAdd(Key(Cell)); if(C.Num()<Size) C.SetNum(Size); return C;
}
void AAstraWorld::TogglePower(FIntVector Cell)
{
 if(Astra::Def(GetBlock(Cell)).Use==TEXT("door"))
 {
  FString State=TEXT("open:")+Key(Cell);
  if(Containers.Contains(State)) Containers.Remove(State); else Containers.Add(State,{});
  SetBlock(Cell,GetBlock(Cell));
 }
 else if(PowerSources.Contains(Cell)) PowerSources.Remove(Cell); else PowerSources.Add(Cell);
 if(Astra::Def(GetBlock(Cell)).Use!=TEXT("door"))
 {if(PowerSources.Contains(Cell)) Containers.FindOrAdd(TEXT("power:")+Key(Cell));else Containers.Remove(TEXT("power:")+Key(Cell));}
 if(Astra::Def(GetBlock(Cell)).Key.Contains(TEXT("button"))) SwitchExpiry.Add(Cell,GetWorld()->GetTimeSeconds()+1.f);
 Sound(TEXT("click"),Astra::Center(Cell),.6);
}
void AAstraWorld::Simulate()
{
 TArray<FIntVector> Expired;for(const auto& E:SwitchExpiry) if(GetWorld()->GetTimeSeconds()>E.Value) Expired.Add(E.Key);
 for(auto P:Expired) {PowerSources.Remove(P);SwitchExpiry.Remove(P);Containers.Remove(TEXT("power:")+Key(P));}
 TMap<FIntVector,int32> Levels; TArray<FIntVector> Queue;
 AAstraCharacter* Player=Cast<AAstraCharacter>(UGameplayStatics::GetPlayerCharacter(this,0));
 if(Player)
 {
  FIntVector Under=Astra::Cell(Player->GetActorLocation()-FVector(0,0,95));
  if(Astra::Def(GetBlock(Under)).Key.Contains(TEXT("pressure_plate"))) {Levels.Add(Under,15);Queue.Add(Under);}
 }
 for(auto P:BeaconBlocks)
 {
  bool Base=true;
  for(int X=-1;X<=1;X++) for(int Y=-1;Y<=1;Y++)
  {
   FString K=Astra::Def(GetBlock(P+FIntVector(X,Y,-1))).Key;
   Base &= K==TEXT("iron_block")||K==TEXT("gold_block")||K==TEXT("diamond_block")||K==TEXT("emerald_block")||K==TEXT("netherite_block");
  }
  if(Base)
  {
   for(int Z=1;Z<18;Z++) Effect(Astra::Center(P)+FVector(0,0,Z*100),FLinearColor(.1f,.85f,1.f),1,0);
   if(Player&&FVector::DistSquared(Player->GetActorLocation(),Astra::Center(P))<FMath::Square(1800.f))
   {Player->SpeedTime=2;Player->Health=FMath::Min(20.f,Player->Health+.15f);}
  }
 }
 for(auto P:PowerSources) {Levels.Add(P,15);Queue.Add(P);}
 for(auto P:RedstoneSources) {Levels.Add(P,15);Queue.Add(P);}
 for(int I=0;I<Queue.Num()&&I<2048;I++)
 {
  FIntVector P=Queue[I]; int Level=Levels[P];
  if(Level<=1) continue;
  for(auto D:Dirs)
  {
   FIntVector N=P+D; FString K=Astra::Def(GetBlock(N)).Key;
   if(K==TEXT("tnt")) {PrimeTNT(N);continue;}
   if(K==TEXT("redstone_wire")||K==TEXT("repeater")||K==TEXT("redstone_lamp")||K==TEXT("piston"))
    if(Levels.FindRef(N)<Level-1) {Levels.Add(N,Level-1);Queue.Add(N);}
  }
 }
 TSet<FIntVector> NextPowered;
 for(const auto& Pair:Levels) NextPowered.Add(Pair.Key);
 TSet<FIntVector> ChangedPower=NextPowered.Difference(PoweredCells).Union(PoweredCells.Difference(NextPowered));
 PoweredCells=NextPowered;
 for(auto P:ChangedPower)
 {
  FString K=Astra::Def(GetBlock(P)).Key;
  if(K==TEXT("redstone_lamp") || K==TEXT("redstone_wire"))
   if(auto* Ch=Chunks.Find(FIntPoint(FloorChunk(P.X),FloorChunk(P.Y)))) (*Ch)->bDirty=true;
 }
 for(auto Pair:Levels)
 {
  FString K=Astra::Def(GetBlock(Pair.Key)).Key;

  if(K==TEXT("piston"))
  {
   FIntVector F=Pair.Key+FIntVector(1,0,0),To=F+FIntVector(1,0,0);
   int Id=GetBlock(F);
   if(Id && GetBlock(To)==0 && Astra::Def(Id).BlastResistance<100 && !Containers.Contains(TEXT("piston:")+Key(Pair.Key)))
   {SetBlock(To,Id);SetBlock(F,B(TEXT("piston_head")));Containers.Add(TEXT("piston:")+Key(Pair.Key),{});}
  }
 }
 TArray<FIntVector> Fluids;FluidAge.GetKeys(Fluids);
 int FluidBudget=96;
 for(auto P:Fluids)
 {
  if(FluidBudget--<=0) break;
  int Id=GetBlock(P),Age=FluidAge.FindRef(P); if(!Astra::Def(Id).bFluid || Age>=4) continue;
  if(Dimension==1&&Id==B(TEXT("water"))) {SetBlock(P,0);continue;}
  const FIntVector Down=P+FIntVector(0,0,-1);
  if(GetBlock(Down)==0) {SetBlock(Down,Id);FluidAge.FindOrAdd(Down)=Age+1;}
  else for(int D=0;D<4;D++)
  {
   FIntVector N=P+Dirs[D];int Other=GetBlock(N);
   if(Id==B(TEXT("water"))&&Other==B(TEXT("lava"))) SetBlock(N,B(TEXT("obsidian")));
   else if(Other==0) {SetBlock(N,Id);FluidAge.FindOrAdd(N)=Age+1;}
  }
  FluidAge.FindOrAdd(P)=4;
 }
 TArray<FIntVector> Crops;CropAge.GetKeys(Crops);
 for(auto P:Crops)
 {
  CropAge[P]+=.5f;
  const FString K=Astra::Def(GetBlock(P)).Key;
  if(CropAge[P]>45)
  {
   if(K.Contains(TEXT("sapling")))
   {
    FString Wood=K.LeftChop(8);
    for(int Z=0;Z<5;Z++) SetBlock(P+FIntVector(0,0,Z),Astra::Find(Wood+TEXT("_log")));
    for(int X=-2;X<=2;X++) for(int Y=-2;Y<=2;Y++) for(int Z=3;Z<=5;Z++)
     if(X||Y||Z==5) SetBlock(P+FIntVector(X,Y,Z),Astra::Find(Wood+TEXT("_leaves")));
   }
   else if(K.Contains(TEXT("crop"))) {SetBlock(P,B(TEXT("wheat_mature")));Effect(Astra::Center(P),FLinearColor(.5,1,.1),3,35);}
   CropAge.Remove(P);
  }
 }
}
void AAstraWorld::LoadPlayer(AAstraCharacter* Player)
{
 if(!Player) return;
 if(LoadedSave)
 {
  Player->bCreative=LoadedSave->bCreative;Player->bFlying=LoadedSave->bCreative&&LoadedSave->bFlying;Player->SelectedSlot=LoadedSave->SelectedSlot;Player->Saturation=LoadedSave->Saturation;Player->Oxygen=LoadedSave->Oxygen;
  Player->GetCharacterMovement()->SetMovementMode(Player->bFlying?MOVE_Flying:MOVE_Falling);
  Player->Health=LoadedSave->Health;Player->Hunger=LoadedSave->Hunger;Player->XP=LoadedSave->XP;
  if(LoadedSave->Inventory.Num()) Player->Inventory=LoadedSave->Inventory;
  Stream(LoadedSave->PlayerPosition,true);
  Player->SetActorLocation(LoadedSave->PlayerPosition,false,nullptr,ETeleportType::TeleportPhysics);
  if(Player->Controller) Player->Controller->SetControlRotation(LoadedSave->PlayerRotation);
 }
 else
 {
  Stream(FVector::ZeroVector,true);
  Player->SetActorLocation(SafeSpawn(FVector::ZeroVector),false,nullptr,ETeleportType::TeleportPhysics);
  if(Player->Controller) Player->Controller->SetControlRotation(FRotator(-12,16,0));
 }
 Player->GetCharacterMovement()->StopMovementImmediately();
 if(Player->Health<=0) Player->Respawn();
 UE_LOG(LogTemp,Display,TEXT("ASTRA: Player spawned at %s, Creative=%d"),*Player->GetActorLocation().ToString(),Player->bCreative);
}
void AAstraWorld::Save(FString Slot,AAstraCharacter* FallbackPlayer)
{
 if((FParse::Param(FCommandLine::Get(),TEXT("AstraTest"))&&Slot==TEXT("AstraWorld"))||CaptureMode>0) return;
 auto* P=Cast<AAstraCharacter>(UGameplayStatics::GetPlayerCharacter(this,0));
 if(!P) P=FallbackPlayer;
 if(!P) return;
 SnapshotEntities();
 UAstraSave* S=Cast<UAstraSave>(UGameplayStatics::CreateSaveGameObject(UAstraSave::StaticClass()));
 S->Seed=Seed;S->Dimension=Dimension;S->Time=TimeOfDay;S->bDragonDefeated=bDragonDefeated;S->BedSpawn=BedSpawn;
 S->PlayerPosition=P->GetActorLocation();S->PlayerRotation=P->GetControlRotation();S->bCreative=P->bCreative;
 S->Health=P->Health;S->Hunger=P->Hunger;S->XP=P->XP;S->Inventory=P->Inventory;
 S->bFlying=P->bFlying;S->SelectedSlot=P->SelectedSlot;S->Saturation=P->Saturation;S->Oxygen=P->Oxygen;
 S->Entities=EntityStates;S->ItemDrops=DropStates;S->PopulatedDimensions=PopulatedDimensions.Array();
 for(const auto& Pair:Changes)
 {
  TArray<FString> Parts;Pair.Key.ParseIntoArray(Parts,TEXT(":"));
  if(Parts.Num()!=4) continue;
  FAstraBlockEdit E;E.Dimension=FCString::Atoi(*Parts[0]);E.Cell=FIntVector(FCString::Atoi(*Parts[1]),FCString::Atoi(*Parts[2]),FCString::Atoi(*Parts[3]));E.Id=Pair.Value;
  S->Edits.Add(E);
 }
 for(const auto& Pair:Containers) {FAstraContainer C;C.Key=Pair.Key;C.Slots=Pair.Value;S->Containers.Add(C);}
 if(!UGameplayStatics::SaveGameToSlot(S,Slot,0)) UE_LOG(LogTemp,Error,TEXT("ASTRA: Save failed"));
}
void AAstraWorld::EndPlay(const EEndPlayReason::Type Reason)
{
 Save(); Super::EndPlay(Reason);
}
void AAstraWorld::RefreshChunks()
{
 for(auto& C:Chunks) C.Value->Destroy(); Chunks.Empty();
}
void AAstraWorld::UpdateSky()
{
 for(TActorIterator<ASkyAtmosphere> It(GetWorld());It;++It) It->GetComponent()->SetVisibility(Dimension!=2);
 float Sun=FMath::Clamp(FMath::Sin(TimeOfDay*2*UE_PI),0.f,1.f);
 for(TActorIterator<ADirectionalLight> It(GetWorld());It;++It)
 {
  It->SetActorRotation(FRotator(-TimeOfDay*360,25,0));
  auto L=It->GetLightComponent(); L->SetIntensity(Dimension==0?.3f+Sun*3.5f:Dimension==1?3.6f:2.8f);
  L->SetCastShadows(Dimension!=1);
  L->SetLightColor(Dimension==1?FLinearColor(1,.55,.32):Dimension==2?FLinearColor(.65,.56,.9):FLinearColor(1,.92,.79));
 }
 for(TActorIterator<ASkyLight> It(GetWorld());It;++It)
 {
  auto L=It->GetLightComponent();L->SetRealTimeCaptureEnabled(Dimension!=2);
  L->SetIntensity(Dimension==0?.65f+Sun*1.1f:Dimension==1?1.7f:1.2f);
 }
 for(TActorIterator<AExponentialHeightFog> It(GetWorld());It;++It)
 {
  auto F=It->GetComponent();
  F->SetFogDensity(Dimension==0?.0035f:Dimension==1?.018f:.006f);
  F->SetFogInscatteringColor(Dimension==0?FLinearColor(.38,.6,.78):Dimension==1?FLinearColor(.24,.035,.012):FLinearColor(.06,.025,.12));
 }
}
void AAstraWorld::Tick(float Delta)
{
 Super::Tick(Delta);
 auto* P=Cast<AAstraCharacter>(UGameplayStatics::GetPlayerCharacter(this,0)); if(!P) return;
 if(!bInitialSpawn && Chunks.Num()==0) LoadPlayer(P);
 if(!bInitialSpawn)
 {
  bInitialSpawn=true;
  if(PopulatedDimensions.Contains(Dimension)) RestoreEntities();
  else if(Dimension==0)
  {
   const TCHAR* Names[]={TEXT("pig"),TEXT("cow"),TEXT("sheep"),TEXT("chicken"),TEXT("horse"),TEXT("villager"),TEXT("iron_golem")};
   for(int I=0;I<7;I++) SpawnMob(Names[I],SafeSpawn(FVector((18+I*3)*100,(I%2?14:4)*100,0)));
  }
  else if(Dimension==1)
  {
   SpawnMob(TEXT("blaze"),FVector(2700,1900,5050));SpawnMob(TEXT("wither_skeleton"),FVector(2700,1000,4800));
   SpawnMob(TEXT("piglin"),SafeSpawn(P->GetActorLocation()+FVector(700,800,0)));
   SpawnMob(TEXT("ghast"),P->GetActorLocation()+FVector(2200,-1800,1400));
   SpawnMob(TEXT("hoglin"),SafeSpawn(P->GetActorLocation()+FVector(-900,900,0)));
   SpawnMob(TEXT("magma_cube"),SafeSpawn(P->GetActorLocation()+FVector(1000,1400,0)));
  }
  else
  {
   if(!bDragonDefeated)
   {
    SpawnMob(TEXT("ender_dragon"),FVector(1500,0,7600));
    for(int I=0;I<8;I++)
    {
     double A=I*UE_PI/4;
     SpawnMob(TEXT("end_crystal"),FVector(FMath::RoundToInt(FMath::Cos(A)*36)*100+50,FMath::RoundToInt(FMath::Sin(A)*36)*100+50,(67+(I%3)*5)*100));
    }
   }
   for(int I=0;I<8;I++) SpawnMob(TEXT("enderman"),SafeSpawn(FVector((I*5-20)*100,1400,0)));
   SpawnMob(TEXT("shulker"),FVector(18050,50,7050));
  }
  PopulatedDimensions.Add(Dimension);
 }
 if(FParse::Param(FCommandLine::Get(),TEXT("AstraTest"))) RunValidation(Delta,P);
 if(CaptureMode>0) RunCapture(Delta,P);
 Stream(P->GetActorLocation());
 TimeOfDay=FMath::Fmod(TimeOfDay+Delta/1200.f,1.f);
 SaveTimer+=Delta;SimTimer+=Delta;SpawnTimer+=Delta;PortalCooldown-=Delta;
 if(SaveTimer>30) {SaveTimer=0;Save();}
 if(SimTimer>.5f) {SimTimer=0;Simulate();UpdateSky();}
 if(SpawnTimer>20)
 {
  SpawnTimer=0;Mobs.RemoveAll([](const auto& M){return !IsValid(M);});
  if(Mobs.Num()<24)
  {
   float Angle=FMath::FRand()*2*UE_PI;
   FVector At=SafeSpawn(P->GetActorLocation()+FVector(FMath::Cos(Angle)*2400,FMath::Sin(Angle)*2400,0));
   FString Name=Dimension==2?TEXT("enderman"):Dimension==1?TEXT("piglin"):(TimeOfDay>.52?TEXT("zombie"):TEXT("sheep"));
   SpawnMob(Name,At);
  }
 }
 FIntVector Feet=Astra::Cell(P->GetActorLocation()-FVector(0,0,75));
 FString Block=Astra::Def(GetBlock(Feet)).Key;
 FString AtBody=Astra::Def(GetBlock(Astra::Cell(P->GetActorLocation()))).Key;
 if(PortalCooldown<=0)
 {
  if(Block==TEXT("nether_portal")||AtBody==TEXT("nether_portal"))
  {PortalDwell+=Delta;if(PortalDwell>(P->bCreative?.3f:2.5f)) {Travel(Dimension==1?0:1,P);return;}}
  else if(Block==TEXT("end_portal")||AtBody==TEXT("end_portal")) {Travel(Dimension==2?0:2,P);return;}
  else if(Block==TEXT("end_gateway")) {P->SetActorLocation(FVector(18050,50,7500));PortalCooldown=4;P->Notify(TEXT("OUTER END  |  End City")); }
  else PortalDwell=0;
 }
 TArray<FIntVector> Detonate;
 for(int I=Fuses.Num()-1;I>=0;I--)
 {
  Fuses[I].Time-=Delta;FIntVector At=Fuses[I].Cell;
  if(FMath::FRand()<Delta*12) Effect(Astra::Center(At)+FVector(0,0,55),FLinearColor(1,.6,.08),1,30);
  if(Fuses[I].Time<=0) {Detonate.Add(At);Fuses.RemoveAtSwap(I);}
 }
 for(auto At:Detonate) {SetBlock(At,0);Explode(Astra::Center(At),4,18);}
 PickupMesh->ClearInstances();
 for(int I=Drops.Num()-1;I>=0;I--)
 {
  auto& D=Drops[I];D.Life-=Delta;
  if(D.Life<299 && FVector::DistSquared(D.Position,P->GetActorLocation())<220*220)
  {int32 Remaining=P->AddItem(D.Stack);if(Remaining<D.Stack.Count) Sound(TEXT("pickup"),D.Position,.35);D.Stack.Count=Remaining;if(Remaining<=0){Drops.RemoveAtSwap(I);continue;}}
  if(D.Life<=0) {Drops.RemoveAtSwap(I);continue;}
  auto Ground=Astra::Cell(D.Position-FVector(0,0,20));
  if(!Astra::Def(GetBlock(Ground)).bSolid || GetBlock(Ground)==0) D.Position.Z-=Delta*250;
  int Instance=PickupMesh->AddInstance(FTransform(FRotator(0,D.Life*65,0),D.Position+FVector(0,0,15+FMath::Sin(D.Life*3)*5),FVector(.18)),true);
  auto Col=Astra::Def(D.Stack.Id).Color;
  PickupMesh->SetCustomDataValue(Instance,0,Col.R,false);PickupMesh->SetCustomDataValue(Instance,1,Col.G,false);PickupMesh->SetCustomDataValue(Instance,2,Col.B,true);
 }
 ParticleMesh->ClearInstances();
 for(int I=Particles.Num()-1;I>=0;I--)
 {
  auto& V=Particles[I];V.Life-=Delta;if(V.Life<=0) {Particles.RemoveAtSwap(I);continue;}
  V.Velocity.Z-=Delta*260;V.Position+=V.Velocity*Delta;
  int Instance=ParticleMesh->AddInstance(FTransform(FRotator(V.Life*170,V.Life*230,0),V.Position,FVector(FMath::Min(.1f,V.Life*.1f))),true);
  ParticleMesh->SetCustomDataValue(Instance,0,V.Color.R,false);ParticleMesh->SetCustomDataValue(Instance,1,V.Color.G,false);ParticleMesh->SetCustomDataValue(Instance,2,V.Color.B,true);
 }
}


void AAstraWorld::SnapshotEntities()
{
 if(!bInitialSpawn) return;
 EntityStates.RemoveAll([this](const FAstraSavedEntity& E){return E.Dimension==Dimension;});
 DropStates.RemoveAll([this](const FAstraSavedDrop& E){return E.Dimension==Dimension;});
 for(AAstraMob* M:Mobs) if(IsValid(M)&&M->Health>0)
 {
  FAstraSavedEntity E;E.Dimension=Dimension;E.Mob=M->MobKey;E.Position=M->GetActorLocation();
  E.Health=M->Health;E.bTamed=M->bTamed;E.bBaby=M->bBaby;EntityStates.Add(E);
 }
 for(const auto& D:Drops) {FAstraSavedDrop E;E.Dimension=Dimension;E.Position=D.Position;E.Stack=D.Stack;E.Life=D.Life;DropStates.Add(E);}
 PopulatedDimensions.Add(Dimension);
}
void AAstraWorld::RestoreEntities()
{
 for(const auto& E:EntityStates) if(E.Dimension==Dimension)
  if(auto* M=SpawnMob(E.Mob,E.Position)) {M->Health=E.Health;M->bTamed=E.bTamed;M->bBaby=E.bBaby;if(E.bBaby)M->SetActorScale3D(FVector(.55f));}
 for(const auto& E:DropStates) if(E.Dimension==Dimension) Drops.Add({E.Position,E.Stack,E.Life});
}
