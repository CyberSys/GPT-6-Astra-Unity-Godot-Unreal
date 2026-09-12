#pragma once
#include "CoreMinimal.h"
#include "GameFramework/GameModeBase.h"
#include "GameFramework/PlayerController.h"
#include "AstraGameMode.generated.h"

UCLASS()
class UNREAL_MINECRAFT_API AAstraPlayerController : public APlayerController
{
    GENERATED_BODY()
public:
    virtual bool InputKey(const FInputKeyEventArgs& Params) override;
    virtual void BeginPlay() override;
};

UCLASS()
class UNREAL_MINECRAFT_API AAstraGameMode : public AGameModeBase
{
    GENERATED_BODY()
public:
    AAstraGameMode();
    virtual void StartPlay() override;
};
