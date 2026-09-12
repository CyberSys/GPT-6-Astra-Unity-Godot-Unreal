#include "AstraCharacter.h"
#include "AstraGeometry.h"
#include "Materials/MaterialInstanceDynamic.h"
#include "AstraHUD.h"
#include "AstraWorld.h"
#include "AstraMob.h"
#include "AstraVehicle.h"
#include "Camera/CameraComponent.h"
#include "Components/CapsuleComponent.h"
#include "Components/InputComponent.h"
#include "GameFramework/CharacterMovementComponent.h"
#include "GameFramework/PlayerController.h"
#include "Kismet/GameplayStatics.h"
#include "ProceduralMeshComponent.h"
#include "DrawDebugHelpers.h"
#include "Engine/World.h"

namespace
{
    void PropBox(TArray<FVector>& V,TArray<int32>& T,TArray<FVector>& N,TArray<FVector2D>& UV,TArray<FLinearColor>& C,
        FVector P,FVector S,FLinearColor Color,int32 Tile=0)
    {
        const FVector Normals[6] = { FVector(1,0,0),FVector(-1,0,0),FVector(0,1,0),FVector(0,-1,0),FVector(0,0,1),FVector(0,0,-1) };
        const FVector AxesU[6] = { FVector(0,1,0),FVector(0,-1,0),FVector(-1,0,0),FVector(1,0,0),FVector(1,0,0),FVector(-1,0,0) };
        const FVector AxesV[6] = { FVector(0,0,1),FVector(0,0,1),FVector(0,0,1),FVector(0,0,1),FVector(0,1,0),FVector(0,1,0) };
        for(int32 F=0;F<6;++F)
        {
            const int32 B=V.Num();
            for(int32 Q=0;Q<4;++Q)
            {
                const float U=(Q==1||Q==2)?1.f:-1.f, W=Q>=2?1.f:-1.f;
                V.Add(P+(Normals[F]+AxesU[F]*U+AxesV[F]*W)*S*.5f); N.Add(Normals[F]); C.Add(Color);
                UV.Add(FVector2D((Tile%32+.03f+(U+1)*.47f)/32.f,(Tile/32+.03f+(1-W)*.47f)/32.f));
            }
            T.Append({B,B+2,B+1,B,B+3,B+2});
        }
    }
}

AAstraCharacter::AAstraCharacter()
{
    PrimaryActorTick.bCanEverTick=true;
    GetCapsuleComponent()->InitCapsuleSize(30.f,88.f);
    Camera=CreateDefaultSubobject<UCameraComponent>(TEXT("FirstPersonCamera"));
    Camera->SetupAttachment(GetCapsuleComponent()); Camera->SetRelativeLocation(FVector(0,0,74)); Camera->bUsePawnControlRotation=true; Camera->FieldOfView=90;
    HeldMesh=CreateDefaultSubobject<UProceduralMeshComponent>(TEXT("ModeledHeldItem"));
    HeldMesh->SetupAttachment(Camera); HeldMesh->SetCollisionEnabled(ECollisionEnabled::NoCollision); HeldMesh->SetCastShadow(false);
    HeldMesh->SetRelativeLocation(FVector(43,25,-28));
    bUseControllerRotationYaw=true;
    GetCharacterMovement()->MaxWalkSpeed=430; GetCharacterMovement()->JumpZVelocity=650; GetCharacterMovement()->GravityScale=1.65f;
    GetCharacterMovement()->AirControl=.65f; GetCharacterMovement()->MaxStepHeight=55; GetCharacterMovement()->MaxFlySpeed=1100;
    GetCharacterMovement()->BrakingDecelerationFlying=4500; GetCharacterMovement()->GroundFriction=8;
    Inventory.SetNum(41);
}

void AAstraCharacter::BeginPlay()
{
    Super::BeginPlay();
    const TCHAR* Starter[] = {TEXT("grass"),TEXT("stone"),TEXT("oak_planks"),TEXT("glass"),TEXT("torch"),TEXT("diamond_pickaxe"),TEXT("obsidian"),TEXT("flint_and_steel"),TEXT("pig_spawn_egg")};
    for(int32 I=0;I<9;++I) { const int32 Id=Astra::Find(Starter[I]);Inventory[I]=FAstraStack(Id,Astra::Def(Id).StackSize); }
    Notify(TEXT("Welcome to ASTRA  |  E inventory  |  Double SPACE flight  |  F4 game mode"));
}

void AAstraCharacter::EndPlay(const EEndPlayReason::Type Reason)
{
    // Save before APawn::EndPlay detaches possession. The explicit fallback also
    // covers controller shutdown paths that already unpossessed this character.
    if(AAstraWorld* W=AAstraWorld::Get(GetWorld()))
    {
        if(IsValid(W))W->Save(TEXT("AstraWorld"),this);
    }
    Super::EndPlay(Reason);
}

FAstraStack& AAstraCharacter::Selected() { if(Inventory.Num()<41) Inventory.SetNum(41); return Inventory[FMath::Clamp(SelectedSlot,0,8)]; }
AAstraHUD* AAstraCharacter::HUD() const { const APlayerController* PC=Cast<APlayerController>(Controller); return PC?Cast<AAstraHUD>(PC->GetHUD()):nullptr; }
bool AAstraCharacter::InterfaceOpen() const { const AAstraHUD* H=HUD(); return bDead||(H&&H->IsOpen()); }

void AAstraCharacter::SetupPlayerInputComponent(UInputComponent* Input)
{
    Super::SetupPlayerInputComponent(Input);
    Input->BindAxisKey(EKeys::MouseX,this,&AAstraCharacter::LookX); Input->BindAxisKey(EKeys::MouseY,this,&AAstraCharacter::LookY);
    Input->BindKey(EKeys::SpaceBar,IE_Pressed,this,&AAstraCharacter::JumpAction);
    Input->BindKey(EKeys::SpaceBar,IE_Released,this,&ACharacter::StopJumping);
    Input->BindKey(EKeys::E,IE_Pressed,this,&AAstraCharacter::InventoryAction);
    Input->BindKey(EKeys::Escape,IE_Pressed,this,&AAstraCharacter::PauseAction);
    Input->BindKey(EKeys::LeftMouseButton,IE_Pressed,this,&AAstraCharacter::AttackAction);
    Input->BindKey(EKeys::LeftMouseButton,IE_Released,this,&AAstraCharacter::StopMining);
    Input->BindKey(EKeys::RightMouseButton,IE_Pressed,this,&AAstraCharacter::UseAction);
    Input->BindKey(EKeys::MiddleMouseButton,IE_Pressed,this,&AAstraCharacter::PickAction);
    Input->BindKey(EKeys::Q,IE_Pressed,this,&AAstraCharacter::DropAction);
    Input->BindKey(EKeys::F,IE_Pressed,this,&AAstraCharacter::SwapAction);
    Input->BindKey(EKeys::F3,IE_Pressed,this,&AAstraCharacter::DebugAction);
    Input->BindKey(EKeys::F4,IE_Pressed,this,&AAstraCharacter::ModeAction);
    Input->BindKey(EKeys::F5,IE_Pressed,this,&AAstraCharacter::DimensionAction);
    Input->BindKey(EKeys::T,IE_Pressed,this,&AAstraCharacter::CommandAction);
    Input->BindKey(EKeys::Slash,IE_Pressed,this,&AAstraCharacter::CommandAction);
    Input->BindKey(EKeys::MouseScrollUp,IE_Pressed,this,&AAstraCharacter::WheelUp);
    Input->BindKey(EKeys::MouseScrollDown,IE_Pressed,this,&AAstraCharacter::WheelDown);
    const FKey Keys[]={EKeys::One,EKeys::Two,EKeys::Three,EKeys::Four,EKeys::Five,EKeys::Six,EKeys::Seven,EKeys::Eight,EKeys::Nine};
    for(FKey Key:Keys) Input->BindKey(Key,IE_Pressed,this,&AAstraCharacter::HotbarKey);
}

void AAstraCharacter::LookX(float V) { if(!InterfaceOpen()) AddControllerYawInput(V*.75f); }
void AAstraCharacter::LookY(float V) { if(!InterfaceOpen()) AddControllerPitchInput(-V*.75f); }
void AAstraCharacter::JumpAction()
{
    if(InterfaceOpen()) return;
    const float Now=GetWorld()->GetTimeSeconds();
    if(bCreative&&Now-LastJump<.3f) { SetGliding(false); bFlying=!bFlying; GetCharacterMovement()->SetMovementMode(bFlying?MOVE_Flying:MOVE_Falling); Notify(bFlying?TEXT("Flight enabled  |  SPACE rise / SHIFT descend"):TEXT("Flight disabled")); }
    else if(!bFlying&&GetCharacterMovement()->IsFalling()&&!bUnderwater&&Inventory.IsValidIndex(37)&&Inventory[37].Id==Astra::Find(TEXT("elytra"))) SetGliding(!bGliding);
    else if(!bFlying) Jump();
    LastJump=Now;
}
void AAstraCharacter::InventoryAction() { if(HUD()) HUD()->ToggleInventory(); StopMining(); }
void AAstraCharacter::PauseAction() { if(HUD()) HUD()->TogglePause(); StopMining(); }
void AAstraCharacter::DebugAction() { bDebug=!bDebug; }
void AAstraCharacter::ModeAction() { SetCreative(!bCreative); }
void AAstraCharacter::DimensionAction() { if(bCreative) if(AAstraWorld* W=AAstraWorld::Get(GetWorld())) W->Travel((W->Dimension+1)%3,this); }
void AAstraCharacter::CommandAction() { if(HUD()) HUD()->OpenCommand(); }
void AAstraCharacter::WheelUp() { if(!InterfaceOpen()) SelectSlot((SelectedSlot+8)%9); }
void AAstraCharacter::WheelDown() { if(!InterfaceOpen()) SelectSlot((SelectedSlot+1)%9); }
void AAstraCharacter::HotbarKey(FKey Key)
{
    const FKey Keys[]={EKeys::One,EKeys::Two,EKeys::Three,EKeys::Four,EKeys::Five,EKeys::Six,EKeys::Seven,EKeys::Eight,EKeys::Nine};
    if(!InterfaceOpen()) for(int32 I=0;I<9;++I) if(Keys[I]==Key) SelectSlot(I);
}
void AAstraCharacter::SelectSlot(int32 Slot) { SelectedSlot=FMath::Clamp(Slot,0,8); Swing=.22f; RefreshHeld(); }
void AAstraCharacter::StopMining() { bAttackHeld=false; MiningProgress=MiningTime=0; }

void AAstraCharacter::Tick(float Dt)
{
    Super::Tick(Dt);
    APlayerController* PC=Cast<APlayerController>(Controller); AAstraWorld* W=AAstraWorld::Get(GetWorld());
    if(!PC||!W) return;
    NoticeTime=FMath::Max(0.f,NoticeTime-Dt); HurtFlash=FMath::Max(0.f,HurtFlash-Dt*1.8f); Swing=FMath::Max(0.f,Swing-Dt*3.f);
    BreakCooldown=FMath::Max(0.f,BreakCooldown-Dt); AttackTimer=FMath::Max(0.f,AttackTimer-Dt); UseTimer=FMath::Max(0.f,UseTimer-Dt);
    if(Inventory.Num()<41) Inventory.SetNum(41);
    if(Selected().Id!=HeldId) RefreshHeld();
    if(IsValid(Vehicle))
    {
        if(bGliding)SetGliding(false);
        bTarget=false;bUnderwater=Astra::Def(W->GetBlock(Astra::Cell(Camera->GetComponentLocation()))).Key==TEXT("water");
        Camera->SetRelativeLocation(FVector(0,0,74));
        HeldMesh->SetRelativeLocation(FVector(43+Swing*7,25-Swing*14,-28-Swing*7));
        HeldMesh->SetRelativeRotation(FRotator(-8-Swing*55,12,-12+Swing*30));
        if(!InterfaceOpen()&&PC->IsInputKeyDown(EKeys::LeftShift))Vehicle->Dismount();
        UpdateSurvival(Dt);return;
    }
    const bool Moving=!InterfaceOpen();
    const bool Sneak=PC->IsInputKeyDown(EKeys::LeftShift);
    const bool Sprint=PC->IsInputKeyDown(EKeys::LeftControl)&&(bCreative||Hunger>6);
    const FAstraItemDef& Feet=Astra::Def(W->GetBlock(Astra::Cell(GetActorLocation()-FVector(0,0,65))));
    const FAstraItemDef& Head=Astra::Def(W->GetBlock(Astra::Cell(Camera->GetComponentLocation())));
    bUnderwater=Head.bFluid&&Head.Key==TEXT("water");
    const bool Swimming=Feet.Key==TEXT("water");
    if(bGliding&&(Swimming||bFlying||bDead||GetCharacterMovement()->IsMovingOnGround()||Inventory[37].Id!=Astra::Find(TEXT("elytra"))))SetGliding(false);
    if(bGliding)UpdateGlide(Dt);
    if(!bFlying)
    {
        if(Swimming&&GetCharacterMovement()->MovementMode!=MOVE_Flying) GetCharacterMovement()->SetMovementMode(MOVE_Flying);
        else if(!Swimming&&GetCharacterMovement()->MovementMode==MOVE_Flying) GetCharacterMovement()->SetMovementMode(MOVE_Falling);
    }
    GetCharacterMovement()->MaxFlySpeed=bFlying?(Sprint?2200.f:1100.f):270.f;
    GetCharacterMovement()->MaxWalkSpeed=bGliding?2100.f:(Sneak?135.f:(Sprint?570.f:430.f))*(SpeedTime>0?1.35f:1.f);
    if(Moving)
    {
        const FVector Forward=FRotationMatrix(FRotator(0,GetControlRotation().Yaw,0)).GetUnitAxis(EAxis::X);
        const FVector Right=FRotationMatrix(FRotator(0,GetControlRotation().Yaw,0)).GetUnitAxis(EAxis::Y);
        if(!bGliding){AddMovementInput(Forward,(PC->IsInputKeyDown(EKeys::W)?1.f:0.f)-(PC->IsInputKeyDown(EKeys::S)?1.f:0.f));
        AddMovementInput(Right,(PC->IsInputKeyDown(EKeys::D)?1.f:0.f)-(PC->IsInputKeyDown(EKeys::A)?1.f:0.f));}
        if(bFlying||Swimming) AddMovementInput(FVector::UpVector,(PC->IsInputKeyDown(EKeys::SpaceBar)?1.f:0.f)-(Sneak?1.f:0.f));
        if(Swimming&&!PC->IsInputKeyDown(EKeys::SpaceBar)&&!bUnderwater) AddMovementInput(FVector::DownVector,.1f);
        bTarget=W->Trace(Camera->GetComponentLocation(),Camera->GetForwardVector(),bCreative?650.f:500.f,TargetCell,PlaceCell);
        if(bTarget)
        {
            DrawDebugBox(GetWorld(),Astra::Center(TargetCell),FVector(50.5f),FColor(225,235,220),false,0,0,1.5f);
            if(bAttackHeld) BreakTarget(Dt);
        }
        else MiningTime=MiningProgress=0;
        if(bAttackHeld&&AttackTimer<=0) AttackAction();
        if(PC->IsInputKeyDown(EKeys::RightMouseButton)&&UseTimer<=0) UseAction();
    }
    else { bTarget=false; StopMining(); }
    BobTime+=Dt*(Sprint?13.f:9.f);
    const float Bob=Moving&&!bFlying&&!bGliding&&GetVelocity().Size2D()>20?FMath::Sin(BobTime)*1.0f:0;
    Camera->SetRelativeLocation(FVector(0,0,(Sneak&&!bFlying&&!bGliding?48.f:74.f)+Bob));
    Camera->SetFieldOfView(FMath::FInterpTo(Camera->FieldOfView,bGliding?100.f:Sprint&&GetVelocity().Size2D()>50?96.f:90.f,Dt,5));
    HeldMesh->SetRelativeLocation(FVector(43+Swing*7,25-Swing*14,-28+Bob-Swing*7));
    HeldMesh->SetRelativeRotation(FRotator(-8-Swing*55,12+FMath::Sin(BobTime*.5f)*1.5f,-12+Swing*30));
    HeldMesh->SetVisibility(!bDead);
    LastVerticalSpeed=GetVelocity().Z;
    UpdateSurvival(Dt);
    if(GetActorLocation().Z<-14000) { if(bCreative) SetActorLocation(W->SafeSpawn(FVector::ZeroVector)); else DamagePlayer(100); }
}

void AAstraCharacter::AttackAction()
{
    if(InterfaceOpen()) return;
    bAttackHeld=true;
    if(AttackTimer>0) return;
    AttackTimer=.43f; Swing=1;
    AAstraWorld* W=AAstraWorld::Get(GetWorld()); if(!W) return;
    const FVector Start=Camera->GetComponentLocation(),Dir=Camera->GetForwardVector();
    const FAstraItemDef& Item=Astra::Def(Selected().Id);
    FHitResult Hit; FCollisionQueryParams Params; Params.AddIgnoredActor(this);
    if(GetWorld()->LineTraceSingleByChannel(Hit,Start,Start+Dir*(Item.Tool==7?750.f:430.f),ECC_Visibility,Params))
        if(AAstraMob* Mob=Cast<AAstraMob>(Hit.GetActor()))
        {
            float Damage=Item.Damage+(StrengthTime>0?4.f:0.f)+Selected().Enchantment*.6f;
            if(GetCharacterMovement()->IsFalling()&&!bFlying) Damage*=1.5f;
            if(Item.Tool==7) Damage+=GetVelocity().Size2D()*.008f;
            Mob->Hit(Damage,Dir*250); WearTool(); W->Sound(TEXT("hit"),Hit.ImpactPoint); return;
        }
    if(bTarget&&bCreative) BreakTarget(.01f);
}

void AAstraCharacter::BreakTarget(float Dt)
{
    AAstraWorld* W=AAstraWorld::Get(GetWorld()); if(!W) return;
    const int32 BlockId=W->GetBlock(TargetCell); const FAstraItemDef& B=Astra::Def(BlockId); const FAstraItemDef& Tool=Astra::Def(Selected().Id);
    if(!BlockId||B.bFluid||(!bCreative&&B.Hardness<0)||(bCreative&&BreakCooldown>0)) return;
    if(MiningCell!=TargetCell) { MiningCell=TargetCell; MiningTime=0; }
    const bool Correct=Tool.Tool>0&&Tool.Tool==B.Tool;
    const float Speed=Correct?(1.f+Tool.Tier*1.65f+Selected().Enchantment*1.5f):1.f;
    const float Duration=FMath::Max(.12f,B.Hardness*(B.Tier>0&&!Correct?4.5f:1.5f)/Speed)*(bUnderwater?3.f:1.f);
    MiningTime+=Dt; MiningProgress=bCreative?1.f:FMath::Clamp(MiningTime/Duration,0.f,1.f);
    Swing=FMath::Max(Swing,FMath::Abs(FMath::Sin(MiningTime*13.f))*.65f);
    if(MiningProgress<1) return;
    if(bCreative&&AttackTimer>.4f&&MiningTime<.005f) return;
    W->SetBlock(TargetCell,0); W->Effect(Astra::Center(TargetCell),B.Color,16,180); W->Sound(TEXT("break"),Astra::Center(TargetCell));
    if(!bCreative)
    {
        if(B.Tier==0||(Correct&&Tool.Tier>=B.Tier))
        {
            int32 DropId=B.Drop.IsEmpty()?BlockId:Astra::Find(B.Drop);
            if(Selected().Enchantment==5) DropId=BlockId;
            if(DropId) W->Drop(Astra::Center(TargetCell),FAstraStack(DropId,Selected().Enchantment==4&&B.Key.Contains(TEXT("ore"))?2:1));
            if(B.Key==TEXT("wheat_mature")) W->Drop(Astra::Center(TargetCell),FAstraStack(Astra::Find(TEXT("wheat_seeds")),1));
            if(B.Key.Contains(TEXT("ore"))) XP+=1;
        }
        WearTool(); Exhaustion+=.15f;
    }
    MiningTime=MiningProgress=0; BreakCooldown=.16f; AttackTimer=.16f; bTarget=false;
}

void AAstraCharacter::UseAction()
{
    if(InterfaceOpen()||UseTimer>0) return;
    UseTimer=.23f; AAstraWorld* W=AAstraWorld::Get(GetWorld()); if(!W) return;
    const FAstraItemDef& Item=Astra::Def(Selected().Id); const FAstraItemDef& Block=Astra::Def(bTarget?W->GetBlock(TargetCell):0);
    APlayerController* PC=Cast<APlayerController>(Controller); const bool Sneak=PC&&PC->IsInputKeyDown(EKeys::LeftShift);
    const FVector Start=Camera->GetComponentLocation(),Dir=Camera->GetForwardVector(); Swing=.65f;
    FHitResult Hit; FCollisionQueryParams Params; Params.AddIgnoredActor(this);
    if(GetWorld()->LineTraceSingleByChannel(Hit,Start,Start+Dir*500,ECC_Visibility,Params))
    {
        if(AAstraVehicle* Ride=Cast<AAstraVehicle>(Hit.GetActor()))if(!Sneak&&Ride->Mount(this)){UseTimer=.7f;return;}
        if(AAstraMob* Mob=Cast<AAstraMob>(Hit.GetActor())) if(Mob->Interact(this,Item.Key)) { UseTimer=.7f; return; }
    }
    if(Item.Key==TEXT("boat")||Item.Key==TEXT("minecart"))
    {
        FVector Position=bTarget?Astra::Center(PlaceCell):Start+Dir*300;
        if(Item.Key==TEXT("boat"))for(float Distance=100;Distance<=600;Distance+=25){const FIntVector Cell=Astra::Cell(Start+Dir*Distance);if(Astra::Def(W->GetBlock(Cell)).Key==TEXT("water")){Position=Astra::Center(Cell)+FVector(0,0,65);break;}}
        if(AAstraVehicle::Spawn(W,Item.Key,Position)){ConsumeSelected();UseTimer=.7f;Notify(TEXT("Vehicle placed. Right-click to board; SHIFT to dismount."));}
        else Notify(TEXT("Minecarts need rails; world limit is eight vehicles."));
        return;
    }
    if(bTarget&&!Sneak)
    {
        const FString K=Block.Key;
        if(K.Contains(TEXT("chest"))||K==TEXT("barrel")||K==TEXT("shulker_box")) { HUD()->OpenStation(TEXT("chest"),TargetCell); return; }
        if(K==TEXT("crafting_table")||K.Contains(TEXT("furnace"))||K==TEXT("smoker")||K==TEXT("enchanting_table")||K==TEXT("brewing_stand")||K==TEXT("anvil")||K==TEXT("smithing_table")||K==TEXT("stonecutter"))
        { HUD()->OpenStation(K,TargetCell); return; }
        if(K.Contains(TEXT("bed")))
        {
            if(W->Dimension!=0) W->Explode(Astra::Center(TargetCell),4.5f,18);
            else { W->BedSpawn=GetActorLocation(); W->TimeOfDay=.26f; Health=FMath::Max(Health,16.f); Notify(TEXT("Spawn point set. A new day begins.")); W->Save(); }
            UseTimer=1; return;
        }
        if(K.Contains(TEXT("lever"))||K.Contains(TEXT("button"))||K.Contains(TEXT("door"))||K.Contains(TEXT("gate"))) { W->TogglePower(TargetCell); return; }
    }
    if(Item.Use==TEXT("food"))
    {
        if(Hunger<20||bCreative||Item.Key.Contains(TEXT("golden")))
        { Hunger=FMath::Min(20.f,Hunger+Item.Food); Saturation=FMath::Min(20.f,Saturation+Item.Food*.65f); if(Item.Key==TEXT("golden_apple")) Health=FMath::Min(20.f,Health+8); ConsumeSelected(); W->Sound(TEXT("eat"),Start); UseTimer=1.2f; }
        return;
    }
    if(Item.Use==TEXT("spawn_egg"))
    { W->SpawnMob(Item.Mob,bTarget?Astra::Center(PlaceCell)+FVector(0,0,40):Start+Dir*400); ConsumeSelected(); UseTimer=.65f; return; }
    if(Item.Use==TEXT("flint_and_steel"))
    {
        if(bTarget&&Block.Key==TEXT("tnt")) W->PrimeTNT(TargetCell);
        else if(bTarget&&!W->IgnitePortal(TargetCell)&&!W->IgnitePortal(PlaceCell)) { const int32 Fire=Astra::Find(TEXT("fire")); if(Fire) W->SetBlock(PlaceCell,Fire); }
        WearTool(); return;
    }
    if(Item.Use==TEXT("ender_eye"))
    {
        if(bTarget&&Block.Key.Contains(TEXT("end_portal_frame"))) { if(W->ActivateEndFrame(TargetCell)) ConsumeSelected(); }
        else { const FIntVector S=W->Stronghold(); const FVector Direction=(Astra::Center(S)-Start).GetSafeNormal(); for(int32 I=1;I<16;++I) W->Effect(Start+Direction*I*90+FVector(0,0,130),FLinearColor(.3f,1,.65f),2,15); Notify(FString::Printf(TEXT("Eye of Ender points to stronghold: X %d  Y %d"),S.X,S.Y)); if(!bCreative&&FMath::FRand()<.2f) ConsumeSelected(); }
        UseTimer=1; return;
    }
    if(Item.Use==TEXT("bucket"))
    {
        // Fluids are intentionally skipped by the normal solid-block targeting ray.
        for(float D=25;D<=500;D+=25)
        {
            FIntVector P=Astra::Cell(Start+Dir*D); FString K=Astra::Def(W->GetBlock(P)).Key;
            if(K==TEXT("water")||K==TEXT("lava")) { W->SetBlock(P,0); if(!bCreative) Selected()=FAstraStack(Astra::Find(K+TEXT("_bucket")),1); RefreshHeld(); return; }
        }
        return;
    }
    if(Item.Use==TEXT("water_bucket")||Item.Use==TEXT("lava_bucket"))
    {
        if(bTarget) { const bool Water=Item.Use==TEXT("water_bucket"); if(Water&&W->Dimension==1) { W->Effect(Astra::Center(PlaceCell),FLinearColor(.8f,.8f,.8f),22,130); Notify(TEXT("Water evaporates in the Nether")); } else W->SetBlock(PlaceCell,Astra::Find(Water?TEXT("water"):TEXT("lava"))); if(!bCreative) Selected()=FAstraStack(Astra::Find(TEXT("bucket")),1); RefreshHeld(); }
        return;
    }
    if(Item.Tool==5&&bTarget&&(Block.Key==TEXT("grass")||Block.Key==TEXT("dirt"))) { W->SetBlock(TargetCell,Astra::Find(TEXT("farmland"))); WearTool(); return; }
    if(Item.Use==TEXT("seeds")&&bTarget&&Block.Key==TEXT("farmland")) { W->SetBlock(PlaceCell,Astra::Find(Item.Key.Contains(TEXT("carrot"))?TEXT("carrot_crop"):Item.Key.Contains(TEXT("potato"))?TEXT("potato_crop"):TEXT("wheat_crop"))); ConsumeSelected(); return; }
    if(Item.Use==TEXT("bone_meal")&&bTarget)
    {
        if(Block.Key.Contains(TEXT("sapling")))
        { FString Wood=Block.Key; Wood.RemoveFromEnd(TEXT("_sapling")); for(int32 Z=0;Z<5;++Z) W->SetBlock(TargetCell+FIntVector(0,0,Z),Astra::Find(Wood+TEXT("_log"))); for(int32 X=-2;X<=2;++X)for(int32 Y=-2;Y<=2;++Y)for(int32 Z=3;Z<6;++Z)if(FMath::Abs(X)+FMath::Abs(Y)<4)W->SetBlock(TargetCell+FIntVector(X,Y,Z),Astra::Find(Wood+TEXT("_leaves"))); }
        else if(Block.Key.Contains(TEXT("crop"))) { W->SetBlock(TargetCell,Astra::Find(TEXT("wheat_mature"))); }
        else return;
        ConsumeSelected(); W->Effect(Astra::Center(TargetCell),FLinearColor(.2f,1,.3f)); return;
    }
    if(Item.Use==TEXT("bow")||Item.Tool==6||Item.Key==TEXT("crossbow")||Item.Key==TEXT("trident"))
    {
        const int32 Arrow=Astra::Find(TEXT("arrow"));
        if(!bCreative&&Item.Key!=TEXT("trident")&&!ConsumeItem(Arrow,1)) { Notify(TEXT("You need arrows")); return; }
        const FVector End=Start+Dir*6500;
        if(GetWorld()->LineTraceSingleByChannel(Hit,Start,End,ECC_Visibility,Params))
        { if(AAstraMob* Mob=Cast<AAstraMob>(Hit.GetActor())) Mob->Hit(8+Selected().Enchantment*2,Dir*400); }
        const FVector ShotEnd=Hit.bBlockingHit?Hit.ImpactPoint:End;
        DrawDebugLine(GetWorld(),Start+FVector(0,0,-15),ShotEnd,FColor(224,211,155),false,.17f,0,2);
        W->Effect(ShotEnd,FLinearColor(.85f,.75f,.5f),5,120); W->Sound(TEXT("bow"),Start); WearTool(); UseTimer=.85f; return;
    }
    if(Item.Key==TEXT("elytra"))
    {
        SetGliding(false);Swap(Selected(),Inventory[37]);RefreshHeld();Notify(TEXT("Elytra equipped. Press SPACE while falling to glide; look down for speed. Fireworks boost."));return;
    }
    if(Item.Use==TEXT("armor"))
    {
        int32 Slot=Item.Key.Contains(TEXT("helmet"))?36:Item.Key.Contains(TEXT("chestplate"))?37:Item.Key.Contains(TEXT("leggings"))?38:39;
        Swap(Selected(),Inventory[Slot]); RefreshHeld(); Notify(TEXT("Armor equipped")); return;
    }
    if(Item.Use==TEXT("potion"))
    {
        if(Item.Key.Contains(TEXT("healing"))) Health=FMath::Min(20.f,Health+10);
        else if(Item.Key.Contains(TEXT("strength"))) StrengthTime=180;
        else if(Item.Key.Contains(TEXT("speed"))) SpeedTime=180;
        else if(Item.Key.Contains(TEXT("fire_resistance"))) ResistanceTime=180;
        else Health=FMath::Min(20.f,Health+6);
        ConsumeSelected(); if(!bCreative) AddItem(FAstraStack(Astra::Find(TEXT("glass_bottle")),1)); Notify(TEXT("Potion effect applied")); UseTimer=1; return;
    }
    if(Item.Use==TEXT("ender_pearl"))
    { if(bTarget) { SetActorLocation(W->SafeSpawn(Astra::Center(PlaceCell))); DamagePlayer(5); ConsumeSelected(); W->Effect(GetActorLocation(),FLinearColor(.6f,.2f,1),30,350); } return; }
    if(Item.Key==TEXT("firework_rocket")&&bGliding&&Inventory[37].Id==Astra::Find(TEXT("elytra"))) { GlideBoostTime=1.6f;LaunchCharacter(Dir*1800+FVector(0,0,300),true,true);W->Effect(GetActorLocation()-Dir*90,FLinearColor(1,.75f,.3f),14,220);ConsumeSelected();UseTimer=.7f;return; }
    if(Item.bBlock&&bTarget)
    {
        const FVector Center=Astra::Center(PlaceCell),Pos=GetActorLocation();
        if(Item.bSolid&&FMath::Abs(Center.X-Pos.X)<80&&FMath::Abs(Center.Y-Pos.Y)<80&&FMath::Abs(Center.Z-Pos.Z)<138) return;
        const FAstraItemDef& Existing=Astra::Def(W->GetBlock(PlaceCell));
        if(Existing.Id&&Existing.bSolid) return;
        W->SetBlock(PlaceCell,Item.Id); W->Sound(TEXT("place"),Center); ConsumeSelected();
    }
}

void AAstraCharacter::PickAction() { if(bCreative&&bTarget) if(AAstraWorld* W=AAstraWorld::Get(GetWorld())) { Selected()=FAstraStack(W->GetBlock(TargetCell),64); RefreshHeld(); } }
void AAstraCharacter::DropAction() { if(InterfaceOpen()||Selected().IsEmpty()) return; if(AAstraWorld* W=AAstraWorld::Get(GetWorld())) { W->Drop(Camera->GetComponentLocation()+Camera->GetForwardVector()*170,FAstraStack(Selected().Id,1)); ConsumeSelected(); } }
void AAstraCharacter::SwapAction() { if(InterfaceOpen()) return; Swap(Selected(),Inventory[40]); RefreshHeld(); }
void AAstraCharacter::ConsumeSelected(int32 Count) { if(bCreative)return; Selected().Count-=Count; if(Selected().IsEmpty()) Selected()=FAstraStack(); RefreshHeld(); }
void AAstraCharacter::WearTool()
{
    if(bCreative) return; const FAstraItemDef& D=Astra::Def(Selected().Id);
    if(D.Durability>0) { if(Selected().Enchantment==3&&FMath::FRand()<.6f)return; if(++Selected().Wear>=D.Durability) { Selected()=FAstraStack(); Notify(TEXT("Your tool broke")); RefreshHeld(); } }
}
void AAstraCharacter::Notify(FString Text) { Notice=MoveTemp(Text); NoticeTime=6; }
void AAstraCharacter::SetCreative(bool Creative)
{
    if(bCreative==Creative)return;
    if(IsValid(Vehicle))Vehicle->Dismount();
    const bool WasFreeFlight=bFlying||GetCharacterMovement()->IsFlying();
    SetGliding(false);bCreative=Creative;bFlying=false;
    // A grounded mode switch must retain Walking: the engine rejects a first
    // jump while Falling, even when the capsule is already resting on a block.
    if(WasFreeFlight)GetCharacterMovement()->SetMovementMode(MOVE_Falling);
    StopMining();
    if(HUD()) HUD()->Close();
    if(!Creative) { for(FAstraStack& S:Inventory)S=FAstraStack(); Health=Hunger=20; Saturation=5; XP=0; Notify(TEXT("SURVIVAL  |  Empty inventory. Gather wood to begin.  E recipes")); }
    else { Health=20; Notify(TEXT("CREATIVE  |  E all items & spawn eggs  |  Double SPACE flight")); }
    bDead=false; RefreshHeld(); if(AAstraWorld* W=AAstraWorld::Get(GetWorld()))W->Save();
}

void AAstraCharacter::Landed(const FHitResult& Hit)
{
    Super::Landed(Hit);
    SetGliding(false);
    if(!bCreative&&!bUnderwater&&LastVerticalSpeed<-900) DamagePlayer(FMath::Max(0.f,(-LastVerticalSpeed-850.f)/140.f));
}

void AAstraCharacter::UpdateSurvival(float Dt)
{
    StrengthTime=FMath::Max(0.f,StrengthTime-Dt); SpeedTime=FMath::Max(0.f,SpeedTime-Dt); ResistanceTime=FMath::Max(0.f,ResistanceTime-Dt);
    if(bCreative||bDead) { Oxygen=20; return; }
    AAstraWorld* W=AAstraWorld::Get(GetWorld()); if(!W) return;
    SurvivalTimer+=Dt;
    if(bUnderwater) Oxygen=FMath::Max(0.f,Oxygen-Dt*1.4f); else Oxygen=FMath::Min(20.f,Oxygen+Dt*8);
    APlayerController* PC=Cast<APlayerController>(Controller);
    if(GetVelocity().Size2D()>50) Exhaustion+=Dt*(PC&&PC->IsInputKeyDown(EKeys::LeftControl)?.18f:.028f);
    if(Exhaustion>=4) { Exhaustion-=4; if(Saturation>0)Saturation=FMath::Max(0.f,Saturation-1);else Hunger=FMath::Max(0.f,Hunger-1); }
    if(SurvivalTimer<1) return; SurvivalTimer=0;
    const FString In=Astra::Def(W->GetBlock(Astra::Cell(GetActorLocation()-FVector(0,0,50)))).Key;
    if(In==TEXT("water"))FireTime=0;
    if(In==TEXT("lava")) { if(ResistanceTime<=0)DamagePlayer(4);FireTime=8; }
    if(In==TEXT("fire")||In==TEXT("magma")||In==TEXT("campfire"))FireTime=4;
    if(FireTime>0) { FireTime-=1;if(ResistanceTime<=0)DamagePlayer(1); }
    if(Oxygen<=0)DamagePlayer(2);
    if(Hunger<=0&&Health>1)DamagePlayer(1);
    else if(Hunger>=18&&Health<20) { Health=FMath::Min(20.f,Health+.5f);Exhaustion+=.5f; }
}

void AAstraCharacter::DamagePlayer(float Amount)
{
    if(bCreative||bDead||Amount<=0)return;
    const float Now=GetWorld()->GetTimeSeconds(); if(Now-LastHit<.45f)return; LastHit=Now;
    float Protection=0;
    for(int32 I=36;I<40&&I<Inventory.Num();++I) if(!Inventory[I].IsEmpty()) { Protection+=.045f*Astra::Def(Inventory[I].Id).Tier; Inventory[I].Wear++; }
    const APlayerController* PC=Cast<APlayerController>(Controller);
    if(PC&&PC->IsInputKeyDown(EKeys::RightMouseButton)&&(Astra::Def(Inventory[40].Id).Use==TEXT("shield")||Astra::Def(Selected().Id).Use==TEXT("shield")))Protection+=.6f;
    Health-=Amount*(1-FMath::Min(.8f,Protection));HurtFlash=.5f;
    if(AAstraWorld* W=AAstraWorld::Get(GetWorld())) W->Sound(TEXT("hurt"),GetActorLocation());
    if(Health>0)return; Health=0; bDead=true; StopMining();
    if(AAstraWorld* W=AAstraWorld::Get(GetWorld())) { for(FAstraStack& S:Inventory)if(!S.IsEmpty()){W->Drop(GetActorLocation()+FVector(FMath::FRandRange(-100.f,100.f),FMath::FRandRange(-100.f,100.f),30),S);S=FAstraStack();} W->Save(); }
    XP=FMath::FloorToFloat(XP*.5f);if(HUD()){HUD()->Close();HUD()->TogglePause();}
}
void AAstraCharacter::Respawn()
{
    SetGliding(false);
    if(IsValid(Vehicle))Vehicle->Dismount();
    AAstraWorld* W=AAstraWorld::Get(GetWorld()); if(!W)return;
    if(W->Dimension!=0)W->Travel(0,this);
    SetActorLocation(W->SafeSpawn(W->BedSpawn.IsNearlyZero()?FVector::ZeroVector:W->BedSpawn));
    Health=Hunger=Oxygen=20; FireTime=0;bDead=false;GetCharacterMovement()->StopMovementImmediately();if(HUD())HUD()->Close();Notify(TEXT("Respawned. Your dropped items can be recovered."));
}

int32 AAstraCharacter::AddItem(FAstraStack Stack)
{
    if(Stack.IsEmpty())return 0; if(Inventory.Num()<41)Inventory.SetNum(41);const int32 Max=Astra::Def(Stack.Id).StackSize;
    for(int32 I=0;I<36;++I)if(Inventory[I].Id==Stack.Id&&Inventory[I].Wear==Stack.Wear&&Inventory[I].Enchantment==Stack.Enchantment)
    {const int32 N=FMath::Min(Stack.Count,FMath::Max(0,Max-Inventory[I].Count));Inventory[I].Count+=N;Stack.Count-=N;if(Stack.Count<=0)return 0;}
    for(int32 I=0;I<36;++I)if(Inventory[I].IsEmpty()){Inventory[I]=Stack;Inventory[I].Count=FMath::Min(Stack.Count,Max);Stack.Count-=Inventory[I].Count;if(Stack.Count<=0)return 0;}

    Notify(TEXT("Inventory full")); return Stack.Count;
}
int32 AAstraCharacter::CountItem(int32 Id) const { int32 N=0; for(int32 I=0;I<FMath::Min(36,Inventory.Num());++I)if(Inventory[I].Id==Id)N+=Inventory[I].Count;return N; }
bool AAstraCharacter::ConsumeItem(int32 Id,int32 Count)
{
    if(CountItem(Id)<Count)return false;
    for(int32 I=0;I<36&&Count>0;++I)if(Inventory[I].Id==Id){const int32 N=FMath::Min(Count,Inventory[I].Count);Inventory[I].Count-=N;Count-=N;if(Inventory[I].IsEmpty())Inventory[I]=FAstraStack();}
    return true;
}
bool AAstraCharacter::CanCraft(const FAstraRecipe& R) const { for(const auto& P:R.Ingredients)if(CountItem(Astra::Find(P.Key))<P.Value)return false;return true; }
bool AAstraCharacter::Craft(const FAstraRecipe& R,int32 Times)
{
    int32 Crafted=0;for(int32 N=0;N<Times;++N){if(!CanCraft(R))break;const TArray<FAstraStack> Before=Inventory;for(const auto& P:R.Ingredients)ConsumeItem(Astra::Find(P.Key),P.Value);if(AddItem(FAstraStack(Astra::Find(R.Output),R.Count))>0){Inventory=Before;Notify(TEXT("Make room in your inventory before crafting"));break;}++Crafted;}
    if(Crafted) { Notify(FString::Printf(TEXT("Crafted %s x%d"),*Astra::Def(Astra::Find(R.Output)).Name,R.Count*Crafted));RefreshHeld();if(AAstraWorld* W=AAstraWorld::Get(GetWorld()))W->Sound(TEXT("ui"),GetActorLocation());return true; }return false;
}

void AAstraCharacter::ExecuteCommand(FString Command)
{
    Command.TrimStartAndEndInline();Command.RemoveFromStart(TEXT("/"));TArray<FString>A;Command.ParseIntoArrayWS(A);if(A.IsEmpty())return;
    AAstraWorld* W=AAstraWorld::Get(GetWorld());if(!W)return;const FString C=A[0].ToLower();
    if(C==TEXT("gamemode")&&A.Num()>1){SetCreative(A[1]==TEXT("creative")||A[1]==TEXT("1"));return;}
    if(C==TEXT("give")&&A.Num()>1){const int32 Id=Astra::Find(A[1]);if(Id){AddItem(FAstraStack(Id,A.Num()>2?FMath::Clamp(FCString::Atoi(*A[2]),1,2304):64));Notify(TEXT("Given ")+Astra::Def(Id).Name);}else Notify(TEXT("Unknown item key"));return;}
    if(C==TEXT("summon")&&A.Num()>1){W->SpawnMob(A[1],GetActorLocation()+Camera->GetForwardVector()*450);Notify(TEXT("Summoned ")+A[1]);return;}
    if(C==TEXT("time")&&A.Num()>1){const FString Value=A.Last();W->TimeOfDay=Value==TEXT("night")?.8f:Value==TEXT("noon")?.5f:.26f;Notify(TEXT("Time updated"));return;}
    if(C==TEXT("tp")&&A.Num()>3){SetActorLocation(W->SafeSpawn(FVector(FCString::Atof(*A[1])*100,FCString::Atof(*A[2])*100,FCString::Atof(*A[3])*100)));Notify(TEXT("Teleported"));return;}
    if(C==TEXT("dimension")&&A.Num()>1){W->Travel(A[1]==TEXT("nether")?1:A[1]==TEXT("end")?2:0,this);return;}
    if(C==TEXT("locate")){const FIntVector S=W->Stronghold();Notify(FString::Printf(TEXT("Stronghold: %d %d %d  |  /tp %d %d %d"),S.X,S.Y,S.Z,S.X,S.Y,S.Z+3));return;}
    if(C==TEXT("kill")){const bool Old=bCreative;bCreative=false;LastHit=-10;DamagePlayer(10000);bCreative=Old;return;}
    if(C==TEXT("save")){W->Save();Notify(TEXT("World saved"));return;}
    if(C==TEXT("clear")){W->ClearMobs();Notify(TEXT("Entities cleared"));return;}
    if(C==TEXT("fly")&&bCreative){bFlying=!bFlying;GetCharacterMovement()->SetMovementMode(bFlying?MOVE_Flying:MOVE_Falling);return;}
    if(C==TEXT("renderdistance")&&A.Num()>1){W->RenderDistance=FMath::Clamp(FCString::Atoi(*A[1]),2,10);Notify(TEXT("Render distance updated"));return;}
    Notify(TEXT("Commands: /gamemode /give /summon /dimension /time /tp /locate /save /clear /fly"));
}

void AAstraCharacter::RefreshHeld()
{
    HeldId=Selected().Id;
    const FAstraItemDef& D=Astra::Def(HeldId);
    AAstraWorld* W=AAstraWorld::Get(GetWorld());
    HeldMesh->ClearAllMeshSections();
    HeldMesh->SetRelativeScale3D(FVector(D.bBlock?.76f:HeldId?.64f:.82f));
    if(D.bBlock)
    {
        TArray<FVector> V,N;TArray<int32> T;TArray<FVector2D> UV;TArray<FLinearColor> C;
        PropBox(V,T,N,UV,C,FVector::ZeroVector,FVector(24),FLinearColor::White,D.TileSide);
        HeldMesh->CreateMeshSection_LinearColor(0,V,T,N,UV,C,TArray<FProcMeshTangent>(),false);
        if(W)HeldMesh->SetMaterial(0,W->TerrainMaterial);
        return;
    }

    FAstraGeometry Body,Metal;
    const FLinearColor Wood(.20f,.085f,.026f),WoodLight(.31f,.15f,.057f),Leather(.065f,.037f,.021f),Brass(.42f,.28f,.105f);
    FLinearColor Steel(.43f,.48f,.52f);
    float Metalness=.82f,Roughness=.30f;
    if(D.Key.Contains(TEXT("diamond"))){Steel=FLinearColor(.115f,.43f,.42f);Metalness=.57f;Roughness=.22f;}
    else if(D.Key.Contains(TEXT("copper"))){Steel=FLinearColor(.52f,.245f,.11f);Metalness=.82f;Roughness=.33f;}
    else if(D.Key.Contains(TEXT("netherite"))){Steel=FLinearColor(.13f,.115f,.15f);Metalness=.82f;Roughness=.31f;}
    else if(D.Key.Contains(TEXT("gold"))){Steel=FLinearColor(.62f,.40f,.095f);Metalness=.86f;Roughness=.25f;}
    else if(D.Key.Contains(TEXT("stone"))){Steel=FLinearColor(.29f,.32f,.34f);Metalness=.05f;Roughness=.75f;}
    else if(D.Key.Contains(TEXT("wood"))){Steel=WoodLight;Metalness=0;Roughness=.72f;}
    const FLinearColor Edge=FMath::Lerp(Steel,FLinearColor(.72f,.8f,.8f),.24f);
    auto B=[&](FVector P,FVector S,FLinearColor C,float Bevel=.55f){Body.Box(P,S,C,Bevel);};
    auto M=[&](FVector P,FVector S,FLinearColor C,float Bevel=.55f){Metal.Box(P,S,C,Bevel);};
    auto Handle=[&](float Top)
    {
        Body.Loft({FVector(0,0,-25),FVector(.5f,0,-18),FVector(.15f,.3f,-3),FVector(0,0,Top)},
            {FVector2D(1.6f,1.8f),FVector2D(1.95f,2.1f),FVector2D(1.6f,1.75f),FVector2D(1.5f,1.6f)},Wood,8);
        // Individually modeled wrapping and subtle longitudinal grain strips.
        for(int32 I=0;I<7;++I)B(FVector(.28f,0,-20+I*2.f),FVector(4.1f,4.6f,1.4f),I%2?Leather:Leather*1.22f,.3f);
        B(FVector(1.51f,.7f,1),FVector(.28f,.28f,15),WoodLight,.1f);
        B(FVector(-1.2f,-1,2),FVector(.25f,.25f,12),WoodLight*.8f,.1f);
        M(FVector(0,0,-25),FVector(4.4f,4.8f,2),Brass,.45f);
        M(FVector(0,0,Top-2),FVector(4.4f,4.8f,4),Steel,.65f);
    };
    auto Blade=[&](const TArray<FVector2D>& Profile,float Thickness,FLinearColor Color)
    {
        TArray<FVector> A,Z;
        for(const FVector2D& P:Profile){A.Add(FVector(Thickness*.5f,P.X,P.Y));Z.Insert(FVector(-Thickness*.5f,P.X,P.Y),0);}
        Metal.Face(A,Color);Metal.Face(Z,Color*.83f);
        for(int32 I=0;I<Profile.Num();++I){int32 J=(I+1)%Profile.Num();Metal.Face({FVector(-Thickness*.5f,Profile[I].X,Profile[I].Y),FVector(-Thickness*.5f,Profile[J].X,Profile[J].Y),FVector(Thickness*.5f,Profile[J].X,Profile[J].Y),FVector(Thickness*.5f,Profile[I].X,Profile[I].Y)},Edge);}
    };

    if(D.Tool==1)
    {
        Handle(17);
        M(FVector(0,0,18),FVector(6,10,7),Steel,1.f);
        for(float Sign:{-1.f,1.f})
            Metal.Loft({FVector(0,Sign*4,18),FVector(0,Sign*9,17.5f),FVector(0,Sign*14,14.5f),FVector(.1f,Sign*18,9.5f),FVector(.15f,Sign*20,5.5f)},
                {FVector2D(2.65f,3.1f),FVector2D(2.3f,2.6f),FVector2D(1.8f,2.1f),FVector2D(.9f,1.3f),FVector2D(.18f,.22f)},Steel,8);
        M(FVector(3.05f,0,18),FVector(.5f,3.5f,2.8f),Brass,.2f);
        M(FVector(-3.05f,0,18),FVector(.5f,3.5f,2.8f),Brass,.2f);
    }
    else if(D.Tool==2)
    {
        Handle(17);M(FVector(0,0,17),FVector(5,8,11),Steel,.7f);
        Blade({FVector2D(2,22),FVector2D(9,23),FVector2D(17,18),FVector2D(17,3),FVector2D(10,1),FVector2D(3,7)},4,Steel);
        Metal.Loft({FVector(0,17,3),FVector(0,17.8f,10),FVector(0,17,18)},{FVector2D(.28f,.4f),FVector2D(.3f,.4f),FVector2D(.2f,.3f)},Edge,6);
        M(FVector(0,-6,16),FVector(5,5,7),Steel,.75f);
        M(FVector(2.6f,0,17),FVector(.4f,2.3f,2.3f),Brass,.3f);
    }
    else if(D.Tool==3)
    {
        Handle(10);
        Blade({FVector2D(-3,8),FVector2D(-7,15),FVector2D(-7,24),FVector2D(-3,29),FVector2D(3,29),FVector2D(7,24),FVector2D(7,15),FVector2D(3,8)},2.8f,Steel);
        M(FVector(1.5f,0,18),FVector(.55f,1.5f,17),Edge,.3f);
    }
    else if(D.Tool==4)
    {
        for(int32 I=0;I<8;++I)B(FVector(0,0,-13+I*1.6f),FVector(4,5,1.4f),I%2?Leather:Wood,.4f);
        M(FVector(0,0,-15),FVector(5.8f,6.5f,4),Brass,1.f);
        Metal.Loft({FVector(0,-10,0),FVector(0,-5,2),FVector(0,0,3),FVector(0,5,2),FVector(0,10,0)},
            {FVector2D(1.2f,1.7f),FVector2D(1.5f,1.7f),FVector2D(2,2.2f),FVector2D(1.5f,1.7f),FVector2D(1.2f,1.7f)},Brass,6);
        Metal.Loft({FVector(0,0,5),FVector(0,0,29),FVector(0,0,40),FVector(0,0,47)},
            {FVector2D(1.6f,4.1f),FVector2D(1.35f,3.5f),FVector2D(.9f,2.3f),FVector2D(.05f,.05f)},Steel,4);
        M(FVector(1.3f,0,22),FVector(.25f,.6f,29),Edge,.1f);
    }
    else if(D.Tool==5)
    {
        Handle(16);M(FVector(0,5,17),FVector(5,16,5),Steel,.8f);
        Metal.Loft({FVector(0,11,17),FVector(0,15,14),FVector(0,16,9)},{FVector2D(2,3),FVector2D(1.5f,2),FVector2D(.4f,1)},Steel,8);
    }
    else if(D.Tool==6||D.Key==TEXT("crossbow"))
    {
        Body.Loft({FVector(10,0,-29),FVector(3,0,-21),FVector(0,0,-9),FVector(0,0,0),FVector(0,0,9),FVector(3,0,21),FVector(10,0,29)},
            {FVector2D(.9f,1.2f),FVector2D(1.5f,2),FVector2D(2,2.5f),FVector2D(2,2.5f),FVector2D(2,2.5f),FVector2D(1.5f,2),FVector2D(.9f,1.2f)},WoodLight,8);
        for(int32 I=-3;I<=3;++I)B(FVector(0,0,I*1.8f),FVector(5,5,1.4f),Leather,.3f);
        Body.Loft({FVector(10,0,-29),FVector(10,0,0),FVector(10,0,29)},{FVector2D(.13f,.13f),FVector2D(.13f,.13f),FVector2D(.13f,.13f)},FLinearColor(.58f,.53f,.38f),5);
        if(D.Key==TEXT("crossbow")){B(FVector(-4,0,-8),FVector(11,9,35),Wood,.8f);M(FVector(3,0,0),FVector(3,8,8),Steel,.6f);}
    }
    else if(D.Tool==7||D.Key==TEXT("trident")||D.Key==TEXT("fishing_rod"))
    {
        Handle(39);
        if(D.Key==TEXT("fishing_rod"))
        {Body.Loft({FVector(0,0,39),FVector(2,0,57),FVector(7,0,67)},{FVector2D(1.5f,1.5f),FVector2D(.8f,.8f),FVector2D(.2f,.2f)},WoodLight,8);M(FVector(3,0,-1),FVector(6,8,8),Steel,.7f);}
        else
        {Metal.Loft({FVector(0,0,38),FVector(0,0,46),FVector(0,0,55),FVector(0,0,64)},{FVector2D(1.6f,2),FVector2D(1.5f,4),FVector2D(1,2.8f),FVector2D(.1f,.1f)},Steel,4);}
        if(D.Key==TEXT("trident"))
        {M(FVector(0,0,46),FVector(4,20,4),Steel,.75f);for(float Sign:{-1.f,1.f})Metal.Loft({FVector(0,Sign*8,45),FVector(0,Sign*10,56),FVector(0,Sign*8,65)},{FVector2D(1.5f,1.7f),FVector2D(1,1.2f),FVector2D(.1f,.1f)},Steel,6);}
    }
    else if(D.Tool==8)
    {
        for(float Sign:{-1.f,1.f}){Metal.Loft({FVector(0,Sign*4,0),FVector(0,Sign*3,13),FVector(0,Sign*1,23)},{FVector2D(1.2f,2),FVector2D(1,1.4f),FVector2D(.1f,.2f)},Steel,6);B(FVector(0,Sign*5,-7),FVector(3,7,11),Leather,.9f);}
        M(FVector(0,0,2),FVector(4,4,3),Brass,.6f);
    }
    else if(D.Use==TEXT("shield"))
    {
        for(int32 I=-2;I<=2;++I)B(FVector(0,I*5.6f,0),FVector(4.5f,5.4f,36-FMath::Abs(I)*2),I%2?Wood:WoodLight,.65f);
        M(FVector(2.8f,0,0),FVector(1.3f,3.5f,36),Steel,.4f);
        for(float S:{-1.f,1.f}){M(FVector(2.8f,0,S*13),FVector(1.4f,28,2.5f),Steel,.5f);for(int32 I=-2;I<=2;++I)M(FVector(3.8f,I*5.6f,S*13),FVector(.8f,1.3f,1.3f),Brass,.3f);}
        Metal.Ellipsoid(FVector(4,0,0),FVector(6,9,9),Steel,10,5);
    }
    else if(D.Use.Contains(TEXT("bucket")))
    {
        Metal.Loft({FVector(0,0,-10),FVector(0,0,4),FVector(0,0,8)},{FVector2D(6,6),FVector2D(8,8),FVector2D(8.5f,8.5f)},Steel,12);
        Body.Ellipsoid(FVector(0,0,8.3f),FVector(14,14,.8f),D.Use==TEXT("bucket")?FLinearColor(.025f,.032f,.036f):D.Color,12,3);
        Metal.Loft({FVector(0,-8,5),FVector(0,-10,15),FVector(0,0,19),FVector(0,10,15),FVector(0,8,5)},{FVector2D(.5f,.5f),FVector2D(.5f,.5f),FVector2D(.5f,.5f),FVector2D(.5f,.5f),FVector2D(.5f,.5f)},Edge,6);
    }
    else if(D.Use==TEXT("spawn_egg"))
    {
        Body.Ellipsoid(FVector::ZeroVector,FVector(12,12,17),D.Color,12,10);
        for(int32 I=0;I<8;++I){const float A=I*2.39996f;Body.Ellipsoid(FVector(FMath::Cos(A)*5.4f,FMath::Sin(A)*5.4f,-4+I%4*2.8f),FVector(2.3f,2.3f,3.6f),D.Color*.38f,6,4);}
    }
    else if(D.Use==TEXT("flint_and_steel"))
    {M(FVector(0,4,0),FVector(4,4,16),Steel,.7f);M(FVector(0,-2,7),FVector(4,12,4),Steel,.7f);Body.Ellipsoid(FVector(0,-5,-2),FVector(6,8,10),FLinearColor(.045f,.055f,.065f),7,5);}
    else if(HeldId)
    {Body.Ellipsoid(FVector::ZeroVector,FVector(10,13,17),D.Color,10,7);B(FVector(0,0,9),FVector(3,4,3),Wood,.4f);}
    else
    {B(FVector(0,0,-5),FVector(9,10,26),FLinearColor(.62f,.37f,.24f),1.2f);B(FVector(0,0,-19),FVector(10,11,12),FLinearColor(.10f,.25f,.29f),1.4f);}

    auto Upload=[&](FAstraGeometry& G,int32 Section,float InRoughness,float InMetalness)
    {
        if(G.V.IsEmpty())return;
        HeldMesh->CreateMeshSection_LinearColor(Section,G.V,G.T,G.N,G.UV,G.C,G.Tangents,false);
        if(W&&W->EntityMaterial)
        {
            UMaterialInstanceDynamic* Material=UMaterialInstanceDynamic::Create(W->EntityMaterial,this);
            Material->SetScalarParameterValue(TEXT("Roughness"),InRoughness);
            Material->SetScalarParameterValue(TEXT("Metallic"),InMetalness);
            HeldMesh->SetMaterial(Section,Material);
        }
    };
    Upload(Body,0,.74f,0);
    Upload(Metal,1,Roughness,Metalness);
}

void AAstraCharacter::SetGliding(bool Enabled)
{
    if(Enabled)
    {
        if(bFlying||bUnderwater||IsValid(Vehicle)||bDead||!Inventory.IsValidIndex(37)||Inventory[37].Id!=Astra::Find(TEXT("elytra")))return;
        const FAstraItemDef& Wings=Astra::Def(Inventory[37].Id);
        if(Wings.Durability>0&&Inventory[37].Wear>=Wings.Durability){Notify(TEXT("Elytra is damaged. Repair it at an anvil."));return;}
    }
    const bool WasGliding=bGliding;bGliding=Enabled;
    GetCharacterMovement()->GravityScale=Enabled?.12f:1.65f;
    GetCharacterMovement()->AirControl=Enabled?0.f:.65f;
    if(Enabled)
    {
        GetCharacterMovement()->SetMovementMode(MOVE_Falling);
        const FVector Direction=FRotationMatrix(FRotator(0,GetControlRotation().Yaw,0)).GetUnitAxis(EAxis::X);
        const float Speed=FMath::Max(650.f,float(GetVelocity().Size2D()));
        GetCharacterMovement()->Velocity=Direction*Speed+FVector(0,0,FMath::Max(-180.f,float(GetVelocity().Z)));
        Notify(TEXT("GLIDING  |  Mouse steers  |  Dive for speed  |  SPACE folds wings  |  RMB fireworks"));
    }
    else {GlideBoostTime=0;if(WasGliding)Notify(TEXT("Wings folded"));}
}

void AAstraCharacter::UpdateGlide(float Dt)
{
    const FVector Look=Camera->GetForwardVector();
    const FVector Horizontal=FVector(Look.X,Look.Y,0).GetSafeNormal();
    UCharacterMovementComponent* Move=GetCharacterMovement();
    GlideBoostTime=FMath::Max(0.f,GlideBoostTime-Dt);
    const float Pitch=FMath::Clamp(float(Look.Z),-.95f,.85f);
    const float TargetSpeed=GlideBoostTime>0?1900.f:FMath::Clamp(850.f-FMath::Max(0.f,Pitch)*550.f+FMath::Max(0.f,-Pitch)*850.f,380.f,1700.f);
    const FVector OldHorizontal(Move->Velocity.X,Move->Velocity.Y,0);
    const FVector NewHorizontal=FMath::VInterpTo(OldHorizontal,Horizontal*TargetSpeed,Dt,1.7f);
    float TargetVertical=-75.f-FMath::Max(0.f,-Pitch)*1000.f;
    if(Pitch>0)TargetVertical=-110.f+FMath::Min(230.f,FMath::Max(0.f,float(OldHorizontal.Size())-650.f)*Pitch*.7f);
    if(GlideBoostTime>0)TargetVertical=Pitch*1150.f+90.f;
    Move->Velocity=NewHorizontal+FVector(0,0,FMath::FInterpTo(float(Move->Velocity.Z),TargetVertical,Dt,2.5f));
    if(!bCreative)
    {
        GlideWearTime+=Dt;
        if(GlideWearTime>=1.f){GlideWearTime-=1;FAstraStack& Wings=Inventory[37];++Wings.Wear;if(Astra::Def(Wings.Id).Durability>0&&Wings.Wear>=Astra::Def(Wings.Id).Durability)SetGliding(false);}
    }
}
