#pragma once
#include "CoreMinimal.h"
#include "GameFramework/Actor.h"
#include "AstraVehicle.generated.h"
class AAstraCharacter;
class AAstraWorld;
class UBoxComponent;
class UProceduralMeshComponent;

// Small runtime vehicles retain the player's Character/controller, inventory and HUD.
UCLASS()
class UNREAL_MINECRAFT_API AAstraVehicle : public AActor
{
    GENERATED_BODY()
public:
    AAstraVehicle();
    static AAstraVehicle* Spawn(AAstraWorld* World,FString Key,FVector Position);
    bool Mount(AAstraCharacter* Player);
    void Dismount();
    virtual void Tick(float DeltaSeconds) override;
    virtual void EndPlay(const EEndPlayReason::Type Reason) override;
    TWeakObjectPtr<AAstraCharacter> Rider;
    FString VehicleKey;
private:
    UPROPERTY() TObjectPtr<AAstraWorld> VoxelWorld;
    UPROPERTY() TObjectPtr<UBoxComponent> HullCollider;
    UPROPERTY() TObjectPtr<UProceduralMeshComponent> BodyMesh;
    UPROPERTY() TArray<TObjectPtr<UProceduralMeshComponent>> MovingMeshes;
    FVector Velocity=FVector::ZeroVector;
    FIntVector RailCell=FIntVector::ZeroValue;
    FIntVector NextRail=FIntVector::ZeroValue;
    float Age=0,CartSpeed=0,WheelAngle=0,WaterFxClock=0;
    int32 SpawnDimension=0;
    bool bCart=false,bOnWater=false,bEnding=false;
    bool FindRail(FVector Position,FIntVector& OutCell) const;
    bool IsRail(FIntVector Cell) const;
    bool Solid(FVector Position) const;
    void BuildModel();
    void UpdateBoat(float DT,FVector Input);
    void UpdateCart(float DT,FVector Input);
};
