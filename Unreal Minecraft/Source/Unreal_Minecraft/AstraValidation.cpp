#include "AstraWorld.h"
#include "AstraCharacter.h"
#include "AstraMob.h"
#include "AstraHUD.h"
#include "AstraVehicle.h"
#include "Kismet/GameplayStatics.h"
#include "Misc/FileHelper.h"
#include "Misc/Paths.h"
#include "HAL/PlatformFileManager.h"
#include "HighResScreenshot.h"
#include "UnrealClient.h"
#include "GameFramework/CharacterMovementComponent.h"
#include "ProceduralMeshComponent.h"

static int32 BTest(const TCHAR* K) {return Astra::Find(K);}

void AAstraWorld::RunValidation(float Delta,AAstraCharacter* P)
{
 if(bTestJumpMonitor)
 {
  if(TestJumpStart<0)
  {
   // Collision and teleport must settle before exercising the ordinary Jump API.
   if(TestClock>.2f&&P->GetCharacterMovement()->IsMovingOnGround())
   {TestJumpStart=TestJumpPeak=P->GetActorLocation().Z;P->Jump();TestClock=0;}
  }
  else
  {
   TestJumpPeak=FMath::Max(TestJumpPeak,float(P->GetActorLocation().Z));
   if(P->GetActorLocation().X<430)P->AddMovementInput(FVector(1,0,0),1.f);
  }
 }
 TestClock+=Delta;
 if(TestClock<(TestStage==4?3.f:TestStage==1?1.6f:1.f)) return;
 TestClock=0;
 auto Check=[&](bool Result,const TCHAR* Name)
 {
  FString Line=FString::Printf(TEXT("%s | %s"),Result?TEXT("PASS"):TEXT("FAIL"),Name);
  TestResults.Add(Line);
  if(Result) {UE_LOG(LogTemp,Display,TEXT("ASTRA_TEST %s"),*Line);}
  else {TestFailures++;UE_LOG(LogTemp,Error,TEXT("ASTRA_TEST %s"),*Line);}
 };
 switch(TestStage++)
 {
 case 0:
 {
  Check(TerrainMaterial&&WaterMaterial&&GlowMaterial&&EntityMaterial,TEXT("Generated gameplay materials load"));
  Check(P->bCreative,TEXT("Fresh world defaults to Creative"));
  if(AAstraHUD* H=P->HUD())
  {
   H->ToggleInventory();H->bSearchFocused=true;
   for(const FKey K:{EKeys::D,EKeys::I,EKeys::A,EKeys::M,EKeys::O,EKeys::N,EKeys::D}) H->HandleKey(K,IE_Pressed);
   Check(H->bInventory&&H->Search==TEXT("diamond"),TEXT("Creative inventory opens and keyboard search accepts text"));
   H->Close();H->TogglePause();Check(UGameplayStatics::IsGamePaused(this),TEXT("Pause menu pauses world simulation"));
   H->HandleKey(EKeys::Escape,IE_Pressed);
   Check(!H->IsOpen()&&!UGameplayStatics::IsGamePaused(this),TEXT("Escape closes pause and resumes mouse gameplay"));
  }
  else Check(false,TEXT("HUD instance exists"));

  Check(Chunks.Num()>=9,TEXT("Initial chunks generated with collision"));
  Check(P->GetActorLocation().Z>3000,TEXT("Player remains above terrain"));
  TSet<FString> Keys;bool Good=true;
  for(const auto& D:Astra::Items()) {if(Keys.Contains(D.Key)) Good=false;Keys.Add(D.Key);if(Astra::Find(D.Key)!=D.Id) Good=false;}
  Check(Good,TEXT("Catalog IDs and names are unique and resolve"));
  Good=true;for(const auto& R:Astra::Recipes()) {if(!Astra::Find(R.Output)) Good=false;for(const auto& I:R.Ingredients) if(!Astra::Find(I.Key)||I.Value<=0) Good=false;}
  Check(Good,TEXT("All recipe ingredients and outputs resolve"));
  int Stone=BTest(TEXT("stone"));
  SetBlock({15,0,90},Stone);SetBlock({16,0,90},Stone);SetBlock({-17,0,90},Stone);
  Check(GetBlock({15,0,90})==Stone&&GetBlock({16,0,90})==Stone&&GetBlock({-17,0,90})==Stone,TEXT("Edits cross positive and negative chunk boundaries"));
  FIntVector Hit,Adj;
  Check(Trace(FVector(1400,50,9050),FVector(1,0,0),500,Hit,Adj)&&Hit==FIntVector(15,0,90)&&Adj==FIntVector(14,0,90),TEXT("Voxel raycast returns correct target and placement face"));
  float HP=P->Health;P->DamagePlayer(10);Check(P->Health==HP,TEXT("Creative player is invulnerable"));
  P->SetCreative(false);
  Check(!P->bCreative&&!P->bFlying&&P->CountItem(Stone)==0,TEXT("Survival removes flight and Creative inventory"));
  P->AddItem(FAstraStack(BTest(TEXT("oak_log")),2));
  bool Crafted=false;
  for(const auto& R:Astra::Recipes()) if(R.Output==TEXT("oak_planks")&&R.Station==TEXT("inventory")) {Crafted=P->Craft(R);break;}
  Check(Crafted&&P->CountItem(BTest(TEXT("oak_planks")))==4,TEXT("Survival log-to-planks recipe consumes input and makes output"));
  // Deterministic obstacle course: 100 cm floor and one additional voxel step,
  // with ample headroom. Natural spawn slopes/trees must not contaminate this test.
  for(int X=-1;X<=8;++X)for(int Y=-2;Y<=2;++Y)
  {
   SetBlock({X,Y,90},BTest(TEXT("stone")));
   for(int Z=91;Z<=96;++Z)SetBlock({X,Y,Z},0);
   if(X>=2)SetBlock({X,Y,91},BTest(TEXT("stone")));
  }
  for(auto& Pair:Chunks)if(Pair.Value->bDirty)
  {Pair.Value->Mesh->bUseAsyncCooking=false;BuildChunk(Pair.Value);Pair.Value->Mesh->bUseAsyncCooking=true;}
  P->StopJumping();P->GetCharacterMovement()->StopMovementImmediately();
  P->SetActorLocation(FVector(50,50,9200),false,nullptr,ETeleportType::TeleportPhysics);
  P->GetCharacterMovement()->SetMovementMode(MOVE_Falling);
  TestJumpStart=-1;TestJumpPeak=0;bTestJumpMonitor=true;

  break;
 }
 case 1:
 {
  bTestJumpMonitor=false;P->StopJumping();
  const float Rise=TestJumpStart>=0?TestJumpPeak-TestJumpStart:0;
  const bool LandedOnStep=TestJumpStart>=0&&P->GetActorLocation().X>=230&&P->GetActorLocation().Z-TestJumpStart>=98&&P->GetCharacterMovement()->IsMovingOnGround();
  UE_LOG(LogTemp,Display,TEXT("ASTRA_JUMP start=%.2f peak=%.2f rise=%.2f end=%s grounded=%d"),TestJumpStart,TestJumpPeak,Rise,*P->GetActorLocation().ToString(),P->GetCharacterMovement()->IsMovingOnGround());
  Check(Rise>100&&LandedOnStep,TEXT("Survival jump clears and lands on a one-block vertical rise"));
  float HP=P->Health;P->DamagePlayer(4);Check(P->Health<HP,TEXT("Survival damage reduces health"));
  P->AddItem(FAstraStack(BTest(TEXT("diamond")),7));
  FIntVector O(8,8,60);
  for(int X=0;X<4;X++) for(int Z=0;Z<5;Z++) SetBlock(O+FIntVector(X,0,Z),BTest(X==0||X==3||Z==0||Z==4?TEXT("obsidian"):TEXT("air")));
  Check(IgnitePortal(O+FIntVector(1,0,1)),TEXT("Player-built obsidian frame ignites"));
  Check(GetBlock(O+FIntVector(1,0,2))==BTest(TEXT("nether_portal")),TEXT("Nether portal interior material blocks activate"));
  Check(!IgnitePortal({4000,4000,90}),TEXT("Invalid empty portal frame rejected"));
  Travel(1,P);
  Check(Dimension==1&&P->CountItem(BTest(TEXT("diamond")))==7,TEXT("Nether travel preserves Survival inventory"));
  SetBlock({-15,-15,55},BTest(TEXT("diamond_block")));
  break;
 }
 case 2:
 {
  Check(Mobs.Num()>=6,TEXT("Nether-specific mobs spawned"));
  Check(GetBlock({27,19,47})==BTest(TEXT("spawner")),TEXT("Nether fortress blaze spawner exists"));
  Travel(0,P);
  Check(GetBlock({15,0,90})==BTest(TEXT("stone")),TEXT("Overworld edits persist after dimension round trip"));
  Travel(1,P);
  Check(GetBlock({-15,-15,55})==BTest(TEXT("diamond_block")),TEXT("Nether edits persist independently"));
  Travel(0,P);
  auto S=Stronghold();
  bool Active=true;
  for(int X=-2;X<=2;X++) for(int Y=-2;Y<=2;Y++)
   if((FMath::Abs(X)==2)!=(FMath::Abs(Y)==2)) Active&=ActivateEndFrame(S+FIntVector(X,Y,0));
  Check(Active&&GetBlock(S)==BTest(TEXT("end_portal")),TEXT("Twelve Eyes activate stronghold End portal"));
  Travel(2,P);
  Check(Dimension==2&&P->CountItem(BTest(TEXT("diamond")))==7,TEXT("End travel preserves inventory"));
  break;
 }
 case 3:
 {
  AAstraMob* Dragon=nullptr;int Crystals=0;
  for(AAstraMob* M:Mobs) if(IsValid(M)) {if(M->MobKey==TEXT("ender_dragon")) Dragon=M;if(M->MobKey==TEXT("end_crystal")) Crystals++;}
  Check(Dragon&&Dragon->bBoss&&Crystals==8,TEXT("End arena has Dragon boss and eight crystals"));
  if(Dragon) {Dragon->Health=Dragon->MaxHealth-20;TestDragonHP=Dragon->Health;}
  for(AAstraMob* M:Mobs) if(IsValid(M)&&M->MobKey==TEXT("end_crystal")) {TestCrystal=M;break;}
  break;
 }
 case 4:
 {
  AAstraMob* Dragon=nullptr;for(AAstraMob* M:Mobs) if(IsValid(M)&&M->MobKey==TEXT("ender_dragon")) Dragon=M;
  Check(Dragon&&Dragon->Health>TestDragonHP,TEXT("End crystals restore Dragon health"));
  if(IsValid(TestCrystal)) TestCrystal->Hit(1000,FVector(0,0,1));
  Check(!IsValid(TestCrystal)||TestCrystal->Health<=0,TEXT("End crystals can be destroyed"));
  if(Dragon) Dragon->Hit(10000,FVector(0,0,1));
  break;
 }
 case 5:
 {
  Check(bDragonDefeated,TEXT("Dragon defeat activates persistent progression event"));
  int Z=Height(0,0)+1;
  Check(GetBlock({1,1,Z})==BTest(TEXT("end_portal")),TEXT("Dragon victory opens exit portal"));
  Travel(0,P);
  FIntVector T(0,-8,45);SetBlock(T,BTest(TEXT("tnt")));SetBlock(T+FIntVector(1,0,0),BTest(TEXT("dirt")));
  PrimeTNT(T);
  break;
 }
 case 6: case 7: case 8: break;
 case 9:
 {
  Check(GetBlock({0,-8,45})==0&&GetBlock({1,-8,45})==0,TEXT("Primed TNT detonates and destroys nearby voxels"));

  FIntVector Wire(8,-8,70);
  SetBlock(Wire,BTest(TEXT("lever")));SetBlock(Wire+FIntVector(1,0,0),BTest(TEXT("redstone_wire")));SetBlock(Wire+FIntVector(2,0,0),BTest(TEXT("redstone_lamp")));
  TogglePower(Wire);Simulate();
  Check(PoweredCells.Contains(Wire+FIntVector(2,0,0)),TEXT("Lever wire lamp circuit propagates power"));
  TogglePower(Wire);Simulate();Check(!PoweredCells.Contains(Wire+FIntVector(2,0,0)),TEXT("Lamp switches off when lever power is removed"));
  FIntVector Water(12,-8,75);
  SetBlock(Water-FIntVector(0,0,1),BTest(TEXT("stone")));SetBlock(Water,BTest(TEXT("water")));Simulate();
  Check(GetBlock(Water+FIntVector(1,0,0))==BTest(TEXT("water")),TEXT("Placed water source spreads into neighboring cells"));
  ClearMobs();P->bCreative=true;
  int Spawned=0;
  for(const auto& Name:AAstraMob::MobKeys())
  {
   AAstraMob* M=SpawnMob(Name,SafeSpawn(FVector(2500+(Spawned%10)*250,-2000+(Spawned/10)*250,0)));
   if(M&&M->Health>0) Spawned++;
  }
  Check(Spawned==AAstraMob::MobKeys().Num(),TEXT("Every registered mob including bosses instantiates in game"));
  int Before=Mobs.Num();FIntVector C(3,5,77);
  SetBlock(C-FIntVector(0,0,2),BTest(TEXT("soul_sand")));
  for(int I=-1;I<=1;I++) SetBlock(C+FIntVector(I,0,-1),BTest(TEXT("soul_sand")));
  for(int I=-1;I<=1;I++) SetBlock(C+FIntVector(I,0,0),BTest(TEXT("wither_skeleton_skull")));
  Check(Mobs.Num()==Before+1&&GetBlock(C)==0,TEXT("Soul sand T and three skulls summon the Wither"));
  auto Boat=AAstraVehicle::Spawn(this,TEXT("boat"),P->GetActorLocation()+FVector(200,0,0));
  Check(Boat&&Boat->Mount(P)&&P->Vehicle==Boat,TEXT("Generated boat accepts a player rider"));
  if(Boat) Boat->Dismount();
  Check(!P->Vehicle,TEXT("Vehicle dismount restores character control"));
  Save(TEXT("AstraAutomationWorld"));
  UAstraSave* R=Cast<UAstraSave>(UGameplayStatics::LoadGameFromSlot(TEXT("AstraAutomationWorld"),0));
  Check(R&&R->Seed==Seed&&R->Inventory.Num()==P->Inventory.Num()&&R->Edits.Num()>20&&R->Entities.Num()>60&&R->bDragonDefeated,TEXT("Actual world save reload preserves inventory edits entities seed and boss state"));
  FString Report=FString::Join(TestResults,TEXT("\n"))+FString::Printf(TEXT("\nRESULT: %d checks, %d failures\n"),TestResults.Num(),TestFailures);
  FFileHelper::SaveStringToFile(Report,*(FPaths::ProjectSavedDir()/TEXT("AstraValidation.txt")));
  UE_LOG(LogTemp,Display,TEXT("ASTRA_TEST COMPLETE checks=%d failures=%d"),TestResults.Num(),TestFailures);
  FPlatformMisc::RequestExitWithStatus(false,TestFailures?1:0);
  break;
 }
 }
}


void AAstraWorld::RunCapture(float Delta,AAstraCharacter* P)
{
 CaptureClock+=Delta;
 if(CaptureStep==0)
 {
  CaptureStep=1;
  if(CaptureMode==3) Travel(1,P);
  else if(CaptureMode==4) Travel(2,P);
  P->bCreative=true;P->bFlying=true;P->GetCharacterMovement()->SetMovementMode(MOVE_Flying);
  P->SelectSlot(CaptureMode==2?0:5);
  FVector At=FVector(-1000,-1800,6100);
  FRotator Look(-22,36,0);
  if(CaptureMode==2||CaptureMode==6) {At=SafeSpawn(FVector::ZeroVector);Look=FRotator(-8,18,0);}
  if(CaptureMode==3) {At=FVector(-400,-2300,5750);Look=FRotator(-13,37,0);}
  if(CaptureMode==4) {At=FVector(0,-4500,7300);Look=FRotator(-2,90,0);}
  if(CaptureMode==5)
  {
   At=FVector(-700,-650,4900);Look=FRotator(-5,15,0);
   ClearMobs();
   const TCHAR* Names[]={TEXT("pig"),TEXT("cow"),TEXT("sheep"),TEXT("creeper"),TEXT("villager"),TEXT("iron_golem")};
   for(int I=0;I<6;I++) SpawnMob(Names[I],SafeSpawn(FVector(350+I*200,(I%2)*300,0)));
  }
  Stream(At,true);P->SetActorLocation(At);if(P->Controller)P->Controller->SetControlRotation(Look);
 }
 if(CaptureClock>5&&CaptureStep==1)
 {
  CaptureStep=2;
  if(CaptureMode==2) if(P->HUD()) P->HUD()->ToggleInventory();
  if(CaptureMode==6)
  {
   P->SetCreative(false);P->AddItem(FAstraStack(Astra::Find(TEXT("oak_log")),8));P->AddItem(FAstraStack(Astra::Find(TEXT("cobblestone")),20));
   P->AddItem(FAstraStack(Astra::Find(TEXT("stick")),12));P->AddItem(FAstraStack(Astra::Find(TEXT("coal")),6));
   if(P->HUD()) P->HUD()->ToggleInventory();
  }
 }
 if(CaptureClock>32&&CaptureStep==2)
 {
  CaptureStep=3;
  FScreenshotRequest::RequestScreenshot(FPaths::ProjectSavedDir()/FString::Printf(TEXT("Screenshots/Astra_Capture%d.png"),CaptureMode),true,false);
  UE_LOG(LogTemp,Display,TEXT("ASTRA_CAPTURE requested scene %d; chunks=%d; frame_ms=%.2f; entities=%d"),CaptureMode,LoadedChunkCount(),Delta*1000.f,EntityCount());
 }
 if(CaptureClock>35&&CaptureStep==3) FPlatformMisc::RequestExit(false);
}
