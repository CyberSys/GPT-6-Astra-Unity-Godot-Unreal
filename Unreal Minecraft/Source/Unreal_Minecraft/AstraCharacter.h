#pragma once
#include "CoreMinimal.h"
#include "GameFramework/Character.h"
#include "AstraRegistry.h"
#include "AstraCharacter.generated.h"

class UCameraComponent;
class UProceduralMeshComponent;
class AAstraHUD;
class AAstraWorld;
class AAstraVehicle;

UCLASS()
class UNREAL_MINECRAFT_API AAstraCharacter : public ACharacter
{
    GENERATED_BODY()
public:
    AAstraCharacter();
    virtual void BeginPlay() override;
    virtual void EndPlay(const EEndPlayReason::Type Reason) override;
    virtual void Tick(float DeltaSeconds) override;
    virtual void SetupPlayerInputComponent(UInputComponent* Input) override;
    virtual void Landed(const FHitResult& Hit) override;
    UPROPERTY() TObjectPtr<AAstraVehicle> Vehicle;
    UPROPERTY() TObjectPtr<UCameraComponent> Camera;
    UPROPERTY() TObjectPtr<UProceduralMeshComponent> HeldMesh;
    UPROPERTY() bool bCreative = true;
    UPROPERTY() float Health = 20, Hunger = 20, XP = 0;
    UPROPERTY() TArray<FAstraStack> Inventory;
    UPROPERTY() int32 SelectedSlot = 0;
    float Oxygen = 20, Saturation = 5, MiningProgress = 0, HurtFlash = 0;
    float FireTime = 0, StrengthTime = 0, SpeedTime = 0, ResistanceTime = 0;
    bool bFlying = false, bGliding = false, bUnderwater = false, bDead = false, bTarget = false, bDebug = false;
    FIntVector TargetCell, PlaceCell;
    FString Notice;
    float NoticeTime = 0;
    FAstraStack& Selected();
    void DamagePlayer(float Amount);
    int32 AddItem(FAstraStack Stack);
    void Notify(FString Text);
    void SetCreative(bool Creative);
    void Respawn();
    void ExecuteCommand(FString Command);
    int32 CountItem(int32 Id) const;
    bool ConsumeItem(int32 Id, int32 Count);
    bool CanCraft(const FAstraRecipe& Recipe) const;
    bool Craft(const FAstraRecipe& Recipe, int32 Times = 1);
    void SelectSlot(int32 Slot);
    void RefreshHeld();
    AAstraHUD* HUD() const;
    void StopMining();
    void ConsumeSelected(int32 Count = 1);
private:
    float GlideBoostTime = 0, GlideWearTime = 0;
    float BreakCooldown = 0;
    float LastJump = -10, LastHit = -10, MiningTime = 0, AttackTimer = 0, UseTimer = 0;
    float LastVerticalSpeed = 0, SurvivalTimer = 0, Exhaustion = 0, BobTime = 0, Swing = 0;
    int32 HeldId = -1;
    FIntVector MiningCell = FIntVector(MAX_int32);
    bool bAttackHeld = false;
    void LookX(float Value);
    void LookY(float Value);
    void JumpAction();
    void InventoryAction();
    void PauseAction();
    void AttackAction();
    void UseAction();
    void PickAction();
    void DropAction();
    void SwapAction();
    void DebugAction();
    void ModeAction();
    void DimensionAction();
    void CommandAction();
    void WheelUp();
    void WheelDown();
    void HotbarKey(FKey Key);
    void BreakTarget(float DeltaSeconds);
    void UpdateSurvival(float DeltaSeconds);
    void WearTool();
    void SetGliding(bool Enabled);
    void UpdateGlide(float DeltaSeconds);
    bool InterfaceOpen() const;
};
