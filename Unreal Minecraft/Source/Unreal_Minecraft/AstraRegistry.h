#pragma once
#include "CoreMinimal.h"
#include "AstraRegistry.generated.h"

USTRUCT()
struct FAstraStack
{
    GENERATED_BODY()
    UPROPERTY() int32 Id = 0;
    UPROPERTY() int32 Count = 0;
    UPROPERTY() int32 Wear = 0;
    UPROPERTY() int32 Enchantment = 0;
    FAstraStack() = default;
    FAstraStack(int32 InId, int32 InCount = 1) : Id(InId), Count(InCount) {}
    bool IsEmpty() const { return Id == 0 || Count <= 0; }
};

struct FAstraItemDef
{
    int32 Id = 0;
    FString Key, Name, Category;
    FLinearColor Color = FLinearColor::White;
    bool bBlock = false, bSolid = true, bTransparent = false, bFluid = false;
    float Hardness = 1.f, BlastResistance = 3.f, Emission = 0.f;
    int32 TileSide = 0, TileTop = 0, TileBottom = 0;
    int32 StackSize = 64, Tool = 0, Tier = 0, Durability = 0, Food = 0;
    float Damage = 1.f;
    FString Drop, Use, Mob;
};

struct FAstraRecipe
{
    FString Name, Station;
    TArray<TPair<FString, int32>> Ingredients;
    FString Output;
    int32 Count = 1;
};

namespace Astra
{
    constexpr float BlockSize = 100.f;
    constexpr int32 ChunkSize = 16;
    constexpr int32 AtlasColumns = 32;
    const TArray<FAstraItemDef>& Items();
    const FAstraItemDef& Def(int32 Id);
    int32 Find(const FString& Key);
    const TArray<FAstraRecipe>& Recipes();
    FIntVector Cell(const FVector& P);
    FVector Center(const FIntVector& P);
}
