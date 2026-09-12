#pragma once
#include "CoreMinimal.h"
#include "GameFramework/Actor.h"
#include "GameFramework/SaveGame.h"
#include "AstraRegistry.h"
#include "AstraWorld.generated.h"

class UProceduralMeshComponent;
class UMaterialInterface;
class AAstraMob;
class AAstraCharacter;
class UInstancedStaticMeshComponent;

USTRUCT()
struct FAstraBlockEdit
{
    GENERATED_BODY()
    UPROPERTY() FIntVector Cell = FIntVector::ZeroValue;
    UPROPERTY() int32 Id = 0;
    UPROPERTY() int32 Dimension = 0;
};

USTRUCT()
struct FAstraContainer
{
    GENERATED_BODY()
    UPROPERTY() FString Key;
    UPROPERTY() TArray<FAstraStack> Slots;
};

USTRUCT()
struct FAstraSavedEntity
{
    GENERATED_BODY()
    UPROPERTY() int32 Dimension = 0;
    UPROPERTY() FString Mob;
    UPROPERTY() FVector Position = FVector::ZeroVector;
    UPROPERTY() float Health = 20;
    UPROPERTY() bool bTamed = false, bBaby = false;
};
USTRUCT()
struct FAstraSavedDrop
{
    GENERATED_BODY()
    UPROPERTY() int32 Dimension = 0;
    UPROPERTY() FVector Position = FVector::ZeroVector;
    UPROPERTY() FAstraStack Stack;
    UPROPERTY() float Life = 300;
};

UCLASS()
class UNREAL_MINECRAFT_API UAstraSave : public USaveGame
{
    GENERATED_BODY()
public:
    UPROPERTY() int32 Version = 2;
    UPROPERTY() int32 Seed = 2622026;
    UPROPERTY() int32 Dimension = 0;
    UPROPERTY() FVector PlayerPosition = FVector::ZeroVector;
    UPROPERTY() FRotator PlayerRotation = FRotator::ZeroRotator;
    UPROPERTY() bool bCreative = true;
    UPROPERTY() bool bFlying = false;
    UPROPERTY() int32 SelectedSlot = 0;
    UPROPERTY() float Saturation = 5, Oxygen = 20;
    UPROPERTY() float Health = 20, Hunger = 20, XP = 0, Time = 0.28f;
    UPROPERTY() TArray<FAstraStack> Inventory;
    UPROPERTY() TArray<FAstraBlockEdit> Edits;
    UPROPERTY() TArray<FAstraContainer> Containers;
    UPROPERTY() TArray<FAstraSavedEntity> Entities;
    UPROPERTY() TArray<FAstraSavedDrop> ItemDrops;
    UPROPERTY() TArray<int32> PopulatedDimensions;
    UPROPERTY() bool bDragonDefeated = false;
    UPROPERTY() FVector BedSpawn = FVector::ZeroVector;
};

UCLASS()
class UNREAL_MINECRAFT_API AAstraChunk : public AActor
{
    GENERATED_BODY()
public:
    AAstraChunk();
    UPROPERTY() TObjectPtr<UProceduralMeshComponent> Mesh;
    FIntPoint Coord;
    TArray<uint16> Blocks;
    bool bDirty = true;
};

UCLASS()
class UNREAL_MINECRAFT_API AAstraWorld : public AActor
{
    GENERATED_BODY()
public:
    AAstraWorld();
    virtual void BeginPlay() override;
    virtual void Tick(float DeltaSeconds) override;
    virtual void EndPlay(const EEndPlayReason::Type Reason) override;
    static AAstraWorld* Get(const UWorld* World);
    int32 Seed = 2622026, Dimension = 0, RenderDistance = 7;
    float TimeOfDay = .28f;
    bool bDragonDefeated = false;
    FVector BedSpawn = FVector::ZeroVector;
    int32 GetBlock(FIntVector P) const;
    void SetBlock(FIntVector P, int32 Id);
    int32 Height(int32 X, int32 Y) const;
    FString Biome(int32 X, int32 Y) const;
    FVector SafeSpawn(FVector Near) const;
    bool Trace(FVector Start, FVector Direction, float Reach, FIntVector& Hit, FIntVector& Adjacent) const;
    void Travel(int32 NewDimension, AAstraCharacter* Player);
    bool IgnitePortal(FIntVector Near);
    bool ActivateEndFrame(FIntVector Cell);
    void Explode(FVector Center, float Radius, float Damage = 12.f);
    void PrimeTNT(FIntVector Cell);
    void Effect(FVector Position, FLinearColor Color, int32 Count = 16, float Strength = 150.f);
    void Sound(FString Name, FVector Position, float Volume = 1.f);
    void Drop(FVector Position, FAstraStack Stack);
    AAstraMob* SpawnMob(FString Key, FVector Position);
    void Save(FString Slot = TEXT("AstraWorld"), AAstraCharacter* FallbackPlayer = nullptr);
    void LoadPlayer(AAstraCharacter* Player);
    TArray<FAstraStack>& Container(FIntVector Cell, int32 Size = 27);
    void TogglePower(FIntVector Cell);
    void ClearMobs();
    void RefreshChunks();
    void DragonDefeated();
    FIntVector Stronghold() const;
    int32 LoadedChunkCount() const { return Chunks.Num(); }
    int32 EntityCount() const;
    UPROPERTY() TObjectPtr<UAstraSave> LoadedSave;
    UPROPERTY() TObjectPtr<UMaterialInterface> TerrainMaterial;
    UPROPERTY() TObjectPtr<UMaterialInterface> WaterMaterial;
    UPROPERTY() TObjectPtr<UMaterialInterface> GlassMaterial;
    UPROPERTY() TObjectPtr<UMaterialInterface> GlowMaterial;
    UPROPERTY() TObjectPtr<UMaterialInterface> EntityMaterial;
    UPROPERTY() TArray<TObjectPtr<AAstraMob>> Mobs;
    UPROPERTY() TObjectPtr<UInstancedStaticMeshComponent> ParticleMesh;
    UPROPERTY() TObjectPtr<UInstancedStaticMeshComponent> PickupMesh;
private:
    UPROPERTY() TMap<FIntPoint,TObjectPtr<AAstraChunk>> Chunks;
    TMap<FString,int32> Changes;
    TArray<FAstraSavedEntity> EntityStates;
    TArray<FAstraSavedDrop> DropStates;
    TSet<int32> PopulatedDimensions;
    void SnapshotEntities();
    void RestoreEntities();
    TMap<FIntVector,int32> Landmarks;
    mutable TMap<FIntPoint,int32> HeightCache;
    mutable TMap<FIntPoint,FString> BiomeCache;
    int32 CalculateHeight(int32 X, int32 Y) const;
    FString CalculateBiome(int32 X, int32 Y) const;
    TMap<FIntVector,int32> FluidAge;
    TMap<FIntVector,float> CropAge;
    TMap<FString,TArray<FAstraStack>> Containers;
    TSet<FIntVector> PowerSources;
    TSet<FIntVector> PoweredCells;
    TSet<FIntVector> RedstoneSources;
    TSet<FIntVector> BeaconBlocks;
    TMap<FIntVector,float> SwitchExpiry;
    struct FFuse { FIntVector Cell; float Time; };
    TArray<FFuse> Fuses;
    struct FDrop { FVector Position; FAstraStack Stack; float Life; };
    TArray<FDrop> Drops;
    struct FParticle { FVector Position, Velocity; FLinearColor Color; float Life; };
    TArray<FParticle> Particles;
    float StreamTimer = 0, SaveTimer = 0, SimTimer = 0, SpawnTimer = 0, PortalCooldown = 0, PortalDwell = 0;
    bool bInitialSpawn = false;
    FString Key(FIntVector P, int32 Dim = -1) const;
    int32 NaturalBlock(FIntVector P) const;
    void BuildChunk(AAstraChunk* Chunk);
    void GenerateChunk(AAstraChunk* Chunk);
    void Stream(FVector Player, bool Immediate = false);
    void BuildLandmarks();
    void Simulate();
    void UpdateSky();
    void RunValidation(float Delta, AAstraCharacter* Player);
    void RunCapture(float Delta, AAstraCharacter* Player);
    float CaptureClock = 0;
    int32 CaptureMode = 0, CaptureStep = 0;
    int32 TestStage = 0, TestFailures = 0;
    float TestClock = 0, TestDragonHP = 0, TestJumpStart = 0, TestJumpPeak = 0;
    bool bTestJumpMonitor = false;
    TArray<FString> TestResults;
    UPROPERTY() TObjectPtr<AAstraMob> TestCrystal;
};
