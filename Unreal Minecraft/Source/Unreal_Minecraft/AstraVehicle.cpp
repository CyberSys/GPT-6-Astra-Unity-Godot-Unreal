#include "AstraVehicle.h"
#include "AstraGeometry.h"
#include "AstraWorld.h"
#include "AstraCharacter.h"
#include "AstraHUD.h"
#include "Components/BoxComponent.h"
#include "Components/CapsuleComponent.h"
#include "GameFramework/CharacterMovementComponent.h"
#include "GameFramework/PlayerController.h"
#include "EngineUtils.h"
#include "Engine/World.h"
#include "Materials/MaterialInterface.h"
#include "InputCoreTypes.h"

AAstraVehicle::AAstraVehicle()
{
    PrimaryActorTick.bCanEverTick=true;PrimaryActorTick.TickInterval=.016f;
    HullCollider=CreateDefaultSubobject<UBoxComponent>(TEXT("VehicleHull"));RootComponent=HullCollider;
    HullCollider->SetCollisionEnabled(ECollisionEnabled::QueryOnly);HullCollider->SetCollisionObjectType(ECC_WorldDynamic);
    HullCollider->SetCollisionResponseToAllChannels(ECR_Ignore);HullCollider->SetCollisionResponseToChannel(ECC_Visibility,ECR_Block);
    BodyMesh=CreateDefaultSubobject<UProceduralMeshComponent>(TEXT("AuthoredVehicle"));BodyMesh->SetupAttachment(RootComponent);BodyMesh->SetCollisionEnabled(ECollisionEnabled::NoCollision);
}

AAstraVehicle* AAstraVehicle::Spawn(AAstraWorld* World,FString Key,FVector Position)
{
    if(!World||!World->GetWorld()||(Key!=TEXT("boat")&&Key!=TEXT("minecart")))return nullptr;
    int32 Count=0;for(TActorIterator<AAstraVehicle> It(World->GetWorld());It;++It)if(IsValid(*It))++Count;
    if(Count>=8)return nullptr;
    FActorSpawnParameters Parameters;Parameters.SpawnCollisionHandlingOverride=ESpawnActorCollisionHandlingMethod::AlwaysSpawn;
    AAstraVehicle* Vehicle=World->GetWorld()->SpawnActor<AAstraVehicle>(AAstraVehicle::StaticClass(),Position,FRotator::ZeroRotator,Parameters);
    if(!Vehicle)return nullptr;Vehicle->VoxelWorld=World;Vehicle->VehicleKey=Key;Vehicle->bCart=Key==TEXT("minecart");Vehicle->SpawnDimension=World->Dimension;
    if(Vehicle->bCart){if(!Vehicle->FindRail(Position,Vehicle->RailCell)){Vehicle->Destroy();return nullptr;}Vehicle->NextRail=Vehicle->RailCell;Vehicle->SetActorLocation(FVector(Vehicle->RailCell.X*100+50,Vehicle->RailCell.Y*100+50,Vehicle->RailCell.Z*100+10));}
    Vehicle->HullCollider->SetBoxExtent(Vehicle->bCart?FVector(74,51,58):FVector(113,57,45));Vehicle->BuildModel();World->Sound(TEXT("place"),Vehicle->GetActorLocation(),.8f);return Vehicle;
}

void AAstraVehicle::BuildModel()
{
    const FLinearColor Wood(.36f,.18f,.058f),LightWood(.54f,.31f,.105f),Iron(.19f,.23f,.26f),Rim(.31f,.36f,.38f),Dark(.045f,.055f,.061f);
    UMaterialInterface* Material=LoadObject<UMaterialInterface>(nullptr,TEXT("/Game/AstraMinecraft/Generated/Materials/M_Entity.M_Entity"));
    FAstraGeometry G;
    if(!bCart){
        const FVector2D Footprint[8]={{-95,-44},{65,-44},{111,-16},{111,16},{65,44},{-95,44},{-113,23},{-113,-23}};
        for(int32 i=0;i<8;++i){int32 j=(i+1)%8;FVector Bottom(Footprint[i]*.78f,0),BottomNext(Footprint[j]*.78f,0);FVector Top(Footprint[i],45),TopNext(Footprint[j],45);FVector Inner(Footprint[i]*.84f,43),InnerNext(Footprint[j]*.84f,43),Floor(Footprint[i]*.70f,10),FloorNext(Footprint[j]*.70f,10);
            G.Face({Bottom,BottomNext,TopNext,Top},Wood);G.Face({FloorNext,Floor,Inner,InnerNext},LightWood);G.Face({Top,TopNext,InnerNext,Inner},LightWood);G.Face({BottomNext,Bottom,Floor,FloorNext},Wood);
            for(int32 Band=1;Band<4;++Band){float T=Band*.22f;FVector A=FMath::Lerp(Bottom,Top,T),B=FMath::Lerp(BottomNext,TopNext,T);G.Loft({A,B},{FVector2D(1.0f,1.0f),FVector2D(1.0f,1.0f)},Dark,4);}
        }
        for(int32 i=-2;i<=2;++i)G.Box(FVector(-5,i*13,9),FVector(164,12,9),i%2?Wood:LightWood,1);
        for(int32 X:{-52,42}){G.Box(FVector(X,0,36),FVector(29,86,9),LightWood,2);for(int32 S:{-1,1})G.Box(FVector(X,S*37,27),FVector(15,11,23),Wood,1);}
        for(int32 S:{-1,1}){G.Box(FVector(-15,S*46,42),FVector(18,9,12),Iron,1);FAstraGeometry Oar;Oar.Loft({FVector(0,0,0),FVector(-28,S*26,0),FVector(-75,S*63,-5)},{FVector2D(3,3),FVector2D(3,3),FVector2D(4,4)},LightWood,8);Oar.Box(FVector(-86,S*77,-6),FVector(31,32,5),Wood,2);auto* M=NewObject<UProceduralMeshComponent>(this);M->SetupAttachment(RootComponent);M->SetCollisionEnabled(ECollisionEnabled::NoCollision);M->RegisterComponent();M->SetRelativeLocation(FVector(-15,S*49,43));Oar.Upload(M,Material);MovingMeshes.Add(M);}
        G.Box(FVector(97,0,44),FVector(14,23,9),Wood,2);G.Spike(FVector(98,0,48),FVector(115,0,49),5,Iron,6);
    }else{
        G.Box(FVector(0,0,20),FVector(137,94,16),Iron,3);
        G.Box(FVector(0,0,31),FVector(123,80,6),Dark,1);
        for(int32 S:{-1,1}){G.Box(FVector(0,S*45,54),FVector(146,10,55),Iron,3);G.Box(FVector(0,S*49,81),FVector(151,13,9),Rim,2);G.Box(FVector(S*70,0,54),FVector(10,91,55),Iron,3);G.Box(FVector(S*72,0,81),FVector(13,107,9),Rim,2);
            for(int32 X:{-48,0,48})for(int32 Z:{39,68})G.Ellipsoid(FVector(X,S*51,Z),FVector(6,4,6),Rim,8,4);
        }
        for(int32 X:{-44,44}){G.Box(FVector(X,0,14),FVector(10,123,10),Dark,2);for(int32 S:{-1,1}){FAstraGeometry Wheel;Wheel.Ellipsoid(FVector::ZeroVector,FVector(31,13,31),Dark,12,6);Wheel.Ellipsoid(FVector(0,S*7,0),FVector(14,5,14),Rim,10,5);for(int32 i=0;i<4;++i){float Angle=i*PI*.5f;Wheel.Loft({FVector::ZeroVector,FVector(FMath::Cos(Angle)*11,S*9,FMath::Sin(Angle)*11)},{FVector2D(2,2),FVector2D(2,2)},Rim,4);}auto* M=NewObject<UProceduralMeshComponent>(this);M->SetupAttachment(RootComponent);M->SetCollisionEnabled(ECollisionEnabled::NoCollision);M->RegisterComponent();M->SetRelativeLocation(FVector(X,S*55,14));Wheel.Upload(M,Material);MovingMeshes.Add(M);}}
    }
    G.Upload(BodyMesh,Material);
}

bool AAstraVehicle::Mount(AAstraCharacter* Player)
{
    if(!Player||Rider.IsValid()||Player->bDead||!VoxelWorld||VoxelWorld->Dimension!=SpawnDimension)return false;
    if(Player->Vehicle&&Player->Vehicle!=this)Player->Vehicle->Dismount();
    Rider=Player;Player->Vehicle=this;Player->bFlying=false;Player->GetCharacterMovement()->StopMovementImmediately();Player->GetCharacterMovement()->DisableMovement();Player->GetCapsuleComponent()->SetCollisionEnabled(ECollisionEnabled::NoCollision);Player->StopMining();
    Player->SetActorLocation(GetActorLocation()+FVector(0,0,bCart?69:42));
    Player->Notify(bCart?TEXT("Minecart: WASD toward a connected rail; SHIFT to dismount"):TEXT("Boat: WASD relative to view; SHIFT to dismount"));
    return true;
}

void AAstraVehicle::Dismount()
{
    if(!Rider.IsValid()){Rider.Reset();return;}AAstraCharacter* Player=Rider.Get();Rider.Reset();Player->Vehicle=nullptr;Player->GetCapsuleComponent()->SetCollisionEnabled(ECollisionEnabled::QueryAndPhysics);Player->GetCharacterMovement()->SetMovementMode(MOVE_Falling);
    auto CapsuleFits=[this](FVector Center){for(int32 X:{-28,0,28})for(int32 Y:{-28,0,28})for(int32 Z:{-82,-40,0,40,82})if(Solid(Center+FVector(X,Y,Z)))return false;return true;};
    FVector Position=GetActorLocation()+FVector(0,0,210);bool Found=false;
    const FVector Directions[]={GetActorRightVector(),-GetActorRightVector(),GetActorForwardVector(),-GetActorForwardVector()};
    for(float Height:{100.f,150.f,220.f}){for(FVector Direction:Directions){FVector Candidate=GetActorLocation()+Direction*150+FVector(0,0,Height);if(CapsuleFits(Candidate)){Position=Candidate;Found=true;break;}}if(Found)break;}
    if(!Found&&VoxelWorld)Position=VoxelWorld->SafeSpawn(GetActorLocation());
    Player->SetActorLocation(Position);Player->Notify(TEXT("Dismounted"));
}
void AAstraVehicle::EndPlay(const EEndPlayReason::Type Reason){bEnding=true;Dismount();Super::EndPlay(Reason);}

bool AAstraVehicle::IsRail(FIntVector Cell) const
{
    if(!VoxelWorld)return false;const FString Key=Astra::Def(VoxelWorld->GetBlock(Cell)).Key;return Key==TEXT("rail")||Key==TEXT("powered_rail");
}
bool AAstraVehicle::FindRail(FVector Position,FIntVector& OutCell) const
{
    FIntVector Cell=Astra::Cell(Position);for(int32 DZ=1;DZ>=-3;--DZ)if(IsRail(Cell+FIntVector(0,0,DZ))){OutCell=Cell+FIntVector(0,0,DZ);return true;}return false;
}
bool AAstraVehicle::Solid(FVector Position) const
{
    if(!VoxelWorld)return true;const FAstraItemDef& Def=Astra::Def(VoxelWorld->GetBlock(Astra::Cell(Position)));return Def.Id!=0&&Def.bSolid&&!Def.bFluid;
}

void AAstraVehicle::Tick(float DeltaSeconds)
{
    Super::Tick(DeltaSeconds);if(!VoxelWorld||VoxelWorld->Dimension!=SpawnDimension){Destroy();return;}const float DT=FMath::Min(DeltaSeconds,.05f);Age+=DT;WaterFxClock-=DT;
    FVector Input=FVector::ZeroVector;bool Paused=false;
    if(Rider.IsValid()){
        AAstraCharacter* Player=Rider.Get();APlayerController* PC=Cast<APlayerController>(Player->GetController());Paused=Player->HUD()&&Player->HUD()->IsOpen();
        if(Player->bDead){Dismount();return;}if(PC&&!Paused){if(PC->IsInputKeyDown(EKeys::LeftShift)){Dismount();return;}
            float Forward=(PC->IsInputKeyDown(EKeys::W)?1.f:0.f)-(PC->IsInputKeyDown(EKeys::S)?1.f:0.f);float Side=(PC->IsInputKeyDown(EKeys::D)?1.f:0.f)-(PC->IsInputKeyDown(EKeys::A)?1.f:0.f);
            const FRotator Yaw(0,PC->GetControlRotation().Yaw,0);Input=Yaw.Vector()*Forward+FRotationMatrix(Yaw).GetUnitAxis(EAxis::Y)*Side;Input=Input.GetClampedToMaxSize(1);
        }
    }
    if(Paused){Velocity=FVector::ZeroVector;CartSpeed=0;}
    else if(bCart)UpdateCart(DT,Input);else UpdateBoat(DT,Input);
    if(Rider.IsValid()){Rider->GetCharacterMovement()->DisableMovement();Rider->SetActorLocation(GetActorLocation()+FVector(0,0,bCart?69:42));}
    if(GetActorLocation().Z<-12000)Destroy();
}

void AAstraVehicle::UpdateBoat(float DT,FVector Input)
{
    FVector Position=GetActorLocation();FIntVector Cell=Astra::Cell(Position);bOnWater=false;float Surface=0;
    for(int32 Z=Cell.Z+2;Z>=Cell.Z-2;--Z){if(Astra::Def(VoxelWorld->GetBlock({Cell.X,Cell.Y,Z})).Key==TEXT("water")){Surface=(Z+1)*100.f;bOnWater=true;break;}}
    FVector Horizontal(Velocity.X,Velocity.Y,0);const float MaxSpeed=bOnWater?590.f:95.f;Horizontal=FMath::VInterpTo(Horizontal,Input*MaxSpeed,DT,bOnWater?2.2f:4.f);Velocity.X=Horizontal.X;Velocity.Y=Horizontal.Y;
    FVector Step=Horizontal*DT;FVector Proposed=Position+Step;bool Blocked=false;
    for(int32 S:{-1,0,1})for(int32 X:{-1,0,1}){FVector Corner=GetActorForwardVector()*(X*88)+GetActorRightVector()*(S*43);if(Solid(Proposed+Corner+FVector(0,0,28)))Blocked=true;}
    if(Rider.IsValid())for(int32 X:{-28,0,28})for(int32 Y:{-28,0,28})for(int32 Z:{70,120})if(Solid(Proposed+FVector(X,Y,Z)))Blocked=true;
    if(!Blocked){Position.X=Proposed.X;Position.Y=Proposed.Y;}else{Velocity.X=Velocity.Y=0;}
    if(bOnWater){Position.Z=FMath::FInterpTo(Position.Z,Surface-12+FMath::Sin(Age*2)*1.6f,DT,5.f);Velocity.Z=0;}
    else{Velocity.Z=FMath::Max(-1400.f,Velocity.Z-DT*980);const float NextZ=Position.Z+Velocity.Z*DT;FIntVector Under=Astra::Cell(FVector(Position.X,Position.Y,NextZ-1));bool Landed=false;for(int32 Z=Astra::Cell(Position-FVector(0,0,1)).Z;Z>=Under.Z;--Z)if(Solid(FVector(Position.X,Position.Y,Z*100+50))){Position.Z=(Z+1)*100.f;Velocity.Z=0;Landed=true;break;}if(!Landed)Position.Z=NextZ;}
    if(Input.SizeSquared2D()>.01f)SetActorRotation(FMath::RInterpTo(GetActorRotation(),FRotator(0,Input.Rotation().Yaw,0),DT,3.f));SetActorLocation(Position);
    const float Stroke=Horizontal.Size()/590;for(int32 i=0;i<MovingMeshes.Num();++i){const float Side=i==0?-1.f:1.f;MovingMeshes[i]->SetRelativeRotation(FRotator(FMath::Sin(Age*5)*Stroke*24,Side*FMath::Cos(Age*5)*Stroke*22,Side*FMath::Sin(Age*5)*Stroke*12));}
    if(bOnWater&&Horizontal.SizeSquared()>10000&&WaterFxClock<=0){WaterFxClock=.25f;VoxelWorld->Effect(Position-GetActorForwardVector()*95+FVector(0,0,13),FLinearColor(.4f,.66f,.75f),4,45);}
}

void AAstraVehicle::UpdateCart(float DT,FVector Input)
{
    if(!IsRail(RailCell)){CartSpeed=0;if(Rider.IsValid())Rider->Notify(TEXT("Minecart needs rails underneath"));return;}
    const FVector Center(RailCell.X*100+50,RailCell.Y*100+50,RailCell.Z*100+10);
    FVector Position=GetActorLocation();const bool Powered=Astra::Def(VoxelWorld->GetBlock(RailCell)).Key==TEXT("powered_rail");
    if(NextRail==RailCell){
        if(Input.SizeSquared2D()<.01f&&CartSpeed<20)return;
        FVector Desired=Input.SizeSquared2D()>.01f?Input:GetActorForwardVector();float BestScore=-2;FIntVector Best=RailCell;
        for(FIntVector Offset:{FIntVector(1,0,0),FIntVector(-1,0,0),FIntVector(0,1,0),FIntVector(0,-1,0)})for(int32 DZ=-1;DZ<=1;++DZ){const FIntVector Candidate=RailCell+Offset+FIntVector(0,0,DZ);if(!IsRail(Candidate))continue;float Score=FVector::DotProduct(FVector(Offset).GetSafeNormal(),Desired);if(Score>BestScore){BestScore=Score;Best=Candidate;}}
        if(Best==RailCell||BestScore<-.1f){CartSpeed=0;return;}NextRail=Best;
    }
    if(!IsRail(NextRail)){NextRail=RailCell;CartSpeed=0;return;}
    const FVector Target(NextRail.X*100+50,NextRail.Y*100+50,NextRail.Z*100+10);if(Solid(Target+FVector(0,0,105))){CartSpeed=0;NextRail=RailCell;return;}FVector Delta=Target-Position;const float Distance=Delta.Size();
    const float TargetSpeed=Input.SizeSquared2D()>.01f?(Powered?760.f:460.f):Powered?400.f:0.f;CartSpeed=FMath::FInterpTo(CartSpeed,TargetSpeed,DT,2.4f);
    if(CartSpeed<4){CartSpeed=0;return;}const float Step=FMath::Min(Distance,CartSpeed*DT);Position+=Delta.GetSafeNormal()*Step;SetActorLocation(Position);if(Delta.SizeSquared2D()>1)SetActorRotation(FMath::RInterpTo(GetActorRotation(),FRotator(0,Delta.Rotation().Yaw,0),DT,8.f));
    WheelAngle+=Step/15.f*180.f/PI;for(auto& Wheel:MovingMeshes)Wheel->SetRelativeRotation(FRotator(WheelAngle,0,0));
    if(Step>=Distance-.1f){RailCell=NextRail;NextRail=RailCell;}
}
