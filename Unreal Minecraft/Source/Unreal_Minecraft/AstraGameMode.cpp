#include "AstraGameMode.h"
#include "AstraCharacter.h"
#include "AstraHUD.h"
#include "AstraWorld.h"
#include "InputKeyEventArgs.h"
#include "Engine/World.h"

AAstraGameMode::AAstraGameMode()
{
    DefaultPawnClass = AAstraCharacter::StaticClass();
    PlayerControllerClass = AAstraPlayerController::StaticClass();
    HUDClass = AAstraHUD::StaticClass();
}

void AAstraGameMode::StartPlay()
{
    if (!AAstraWorld::Get(GetWorld())) GetWorld()->SpawnActor<AAstraWorld>();
    Super::StartPlay();
}

void AAstraPlayerController::BeginPlay()
{
    Super::BeginPlay();
    bShouldPerformFullTickWhenPaused=true;
    FInputModeGameOnly Mode;
    SetInputMode(Mode);
    bShowMouseCursor = false;
}

bool AAstraPlayerController::InputKey(const FInputKeyEventArgs& Params)
{
    if (AAstraHUD* H = Cast<AAstraHUD>(GetHUD()))
        if (H->IsOpen() && H->HandleKey(Params.Key, Params.Event)) return true;
    return Super::InputKey(Params);
}
