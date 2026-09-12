#pragma once
#include "CoreMinimal.h"
#include "GameFramework/Actor.h"
#include "AstraRegistry.h"
#include "AstraMob.generated.h"
class AAstraWorld;
class AAstraCharacter;
class UBoxComponent;
class UProceduralMeshComponent;
class UMaterialInterface;

UCLASS()
class UNREAL_MINECRAFT_API AAstraMob : public AActor
{
    GENERATED_BODY()
public:
    AAstraMob();
    virtual void Tick(float DeltaSeconds) override;
    void Init(FString Key,AAstraWorld* InWorld);
    void Hit(float Damage,FVector Direction);
    bool Interact(AAstraCharacter* Player,FString ItemKey);
    static TArray<FString> MobKeys();
    FString MobKey;
    float Health=20.f,MaxHealth=20.f;
    bool bBoss=false;
    bool bTamed=false;
    bool bBaby=false;
    UPROPERTY() TObjectPtr<AAstraWorld> VoxelWorld;
private:
    UPROPERTY() TObjectPtr<UBoxComponent> Collider;
    UPROPERTY() TObjectPtr<UMaterialInterface> SkinMaterial;
    UPROPERTY() TObjectPtr<UMaterialInterface> GlowMaterial;
    UPROPERTY() TArray<TObjectPtr<UProceduralMeshComponent>> Meshes;
    struct FPart{UProceduralMeshComponent* Mesh=nullptr;FVector Base;FRotator Rotation;FName Name;int32 Motion=0;float Phase=0;};
    TArray<FPart> Parts;
    TWeakObjectPtr<AAstraCharacter> Player;
    FVector Home=FVector::ZeroVector,MoveDirection=FVector::ZeroVector,Impulse=FVector::ZeroVector;
    float Age=0,DecisionClock=0,AttackClock=0,SpecialClock=0,WalkClock=0,HurtClock=0,DeathClock=0,VerticalSpeed=0,Fuse=0,LoveClock=0;
    float BodyHeight=170,Speed=140,Damage=3,Provoked=0,ModelScale=1;
    int32 Family=0,Experience=5;
    bool bHostile=false,bFlying=false,bAquatic=false,bDead=false,bGrounded=false,bStationary=false,bSheared=false;
    FRandomStream Random;
    FLinearColor BaseColor,AccentColor;
    FString AbsorbedBlock;
    UProceduralMeshComponent* Piece(FName Name,FVector Position,FVector Size,FLinearColor Color,int32 Motion=0,float Phase=0,bool Glow=false,int32 Shape=0,USceneComponent* Parent=nullptr);
    UProceduralMeshComponent* Geometry(FName Name,FVector Position,struct FAstraGeometry& Data,int32 Motion=0,float Phase=0,bool Glow=false,USceneComponent* Parent=nullptr);
    void BuildModel();
    void BuildQuadruped();
    void BuildHumanoid();
    void BuildDragon();
    void BuildWither();
    void BuildFloating();
    void BuildCreeper();
    void BuildSpider();
    void BuildSmallAnimal();
    void Animate(float DeltaSeconds);
    void Think(float DeltaSeconds);
    void Move(float DeltaSeconds);
    void Shoot(FVector Target,FLinearColor Color,float ProjectileSpeed=700,float ExplosionRadius=0,float ProjectileDamage=4);
    void Die();
    void TeleportNear(FVector Location);
};

UCLASS()
class UNREAL_MINECRAFT_API AAstraProjectile : public AActor
{
    GENERATED_BODY()
public:
    AAstraProjectile();
    virtual void Tick(float DeltaSeconds) override;
    void Init(AAstraWorld* InWorld,AAstraMob* InOwner,FVector InVelocity,FLinearColor InColor,float Radius,float InDamage);
    UPROPERTY() TObjectPtr<AAstraWorld> VoxelWorld;
    TWeakObjectPtr<AAstraMob> Shooter;
private:
    UPROPERTY() TObjectPtr<UProceduralMeshComponent> Mesh;
    FVector Velocity;
    FLinearColor Color;
    float Life=8,Explosion=0,Damage=4,TrailClock=0;
};
