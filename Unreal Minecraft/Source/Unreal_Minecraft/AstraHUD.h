#pragma once
#include "CoreMinimal.h"
#include "GameFramework/HUD.h"
#include "AstraRegistry.h"
#include "AstraHUD.generated.h"

class AAstraCharacter;
class UTexture2D;

UCLASS()
class UNREAL_MINECRAFT_API AAstraHUD : public AHUD
{
    GENERATED_BODY()
public:
    AAstraHUD();
    virtual void DrawHUD() override;
    virtual void Tick(float DeltaSeconds) override;
    bool bInventory = false, bPause = false, bCommand = false, bSearchFocused = false;
    FString Search, Station;
    FIntVector StationCell = FIntVector::ZeroValue;
    FAstraStack CursorStack;
    bool IsOpen() const { return bInventory || bPause || bCommand; }
    void ToggleInventory();
    void TogglePause();
    void OpenStation(FString InStation, FIntVector Cell);
    void OpenCommand();
    void Close();
    bool HandleKey(FKey Key, EInputEvent Event);
private:
    struct FHitBox { FBox2D Rect; FString Kind; int32 Index; };
    TArray<FHitBox> Hits;
    TArray<int32> FilteredItems, FilteredRecipes;
    TArray<FAstraStack> CraftSlots;
    FString Category = TEXT("All Items"), LastFilter;
    int32 Page = 0, RecipePage = 0, HoverItem = 0;
    float Scale = 1, OriginX = 0, OriginY = 0, MX = 0, MY = 0;
    float FurnaceTimer = 0;
    int32 FurnaceRecipe = -1;
    FIntVector FurnaceCell = FIntVector::ZeroValue;
    FString FurnaceStation;
    UPROPERTY() TObjectPtr<UTexture2D> Atlas;
    AAstraCharacter* Player() const;
    void SetCursor(bool Visible);
    void Panel();
    void DrawCreative();
    void DrawSurvival();
    void DrawPause();
    void DrawHotbar();
    void DrawRecipes(float X, float Y);
    void Box(float X, float Y, float W, float H, FLinearColor Color);
    void Border(float X, float Y, float W, float H, FLinearColor Color, float Thickness = 1);
    void Label(FString Text, float X, float Y, float Size = 1, FLinearColor Color = FLinearColor::White);
    void Button(FString Text, float X, float Y, float W, float H, FString Kind, int32 Index = 0, bool Selected = false);
    void Slot(const FAstraStack& Stack, float X, float Y, float Size, FString Kind, int32 Index, bool Selected = false);
    void Icon(int32 Id, float X, float Y, float Size);
    void Hit(float X, float Y, float W, float H, FString Kind, int32 Index);
    void Click(bool Right);
    void MoveStack(FAstraStack& Destination, bool Right);
    void Refilter();
    bool StationAllows(const FAstraRecipe& Recipe) const;
    void RunRecipe(int32 Index, int32 Times);
    void Enchant();
    int32 GridRecipe() const;
};
