#include "AstraHUD.h"
#include "AstraCharacter.h"
#include "AstraWorld.h"
#include "AstraMob.h"
#include "Engine/Canvas.h"
#include "Engine/Engine.h"
#include "Engine/Texture2D.h"
#include "GameFramework/PlayerController.h"
#include "GameFramework/CharacterMovementComponent.h"
#include "Kismet/GameplayStatics.h"

namespace
{
    const FLinearColor Ink(.033f,.045f,.057f,.97f), Surface(.064f,.081f,.095f,1), Edge(.20f,.25f,.26f,1);
    const FLinearColor Accent(.63f,.86f,.52f,1), Muted(.52f,.60f,.61f,1), Paper(.91f,.94f,.87f,1);
}

AAstraHUD::AAstraHUD() { PrimaryActorTick.bCanEverTick=true;PrimaryActorTick.bTickEvenWhenPaused=true;CraftSlots.SetNum(9); }
AAstraCharacter* AAstraHUD::Player() const { return PlayerOwner?Cast<AAstraCharacter>(PlayerOwner->GetPawn()):nullptr; }
void AAstraHUD::SetCursor(bool Visible)
{
    if(!PlayerOwner)return;
    PlayerOwner->bShowMouseCursor=Visible;
    FInputModeGameAndUI UI; UI.SetHideCursorDuringCapture(false); UI.SetLockMouseToViewportBehavior(EMouseLockMode::DoNotLock);
    if(Visible) PlayerOwner->SetInputMode(UI); else {FInputModeGameOnly Game;PlayerOwner->SetInputMode(Game);}
    PlayerOwner->ResetIgnoreLookInput();PlayerOwner->ResetIgnoreMoveInput();
    PlayerOwner->SetIgnoreLookInput(Visible);PlayerOwner->SetIgnoreMoveInput(Visible);
}
void AAstraHUD::ToggleInventory()
{
    if(bInventory){Close();return;} Close();bInventory=true;Station.Empty();Search.Empty();LastFilter.Empty();Page=RecipePage=0;bSearchFocused=false;SetCursor(true);
}
void AAstraHUD::TogglePause()
{
    if(IsOpen()){Close();return;}bPause=true;SetCursor(true);if(PlayerOwner)PlayerOwner->SetPause(true);
}
void AAstraHUD::OpenStation(FString InStation,FIntVector Cell)
{
    Close();bInventory=true;Station=MoveTemp(InStation);StationCell=Cell;Search.Empty();LastFilter.Empty();Page=RecipePage=0;SetCursor(true);
}
void AAstraHUD::OpenCommand() { Close();bCommand=true;bSearchFocused=true;Search=TEXT("/");SetCursor(true); }
void AAstraHUD::Close()
{
    if(bPause&&PlayerOwner)PlayerOwner->SetPause(false);
    if(AAstraCharacter* P=Player())
    {
        if(!CursorStack.IsEmpty()){if(P->bCreative&&bInventory&&Station.IsEmpty())P->Selected()=CursorStack;else {const int32 Left=P->AddItem(CursorStack);if(Left>0)if(AAstraWorld* W=AAstraWorld::Get(GetWorld())){CursorStack.Count=Left;W->Drop(P->GetActorLocation()+P->GetActorForwardVector()*180,CursorStack);}}CursorStack=FAstraStack();}
        for(FAstraStack& S:CraftSlots)if(!S.IsEmpty()){const int32 Left=P->AddItem(S);if(Left>0)if(AAstraWorld* W=AAstraWorld::Get(GetWorld())){S.Count=Left;W->Drop(P->GetActorLocation()+P->GetActorForwardVector()*180,S);}S=FAstraStack();}
        P->RefreshHeld();
    }
    bInventory=bPause=bCommand=bSearchFocused=false;Search.Empty();SetCursor(false);
}

void AAstraHUD::Box(float X,float Y,float W,float H,FLinearColor Color) { DrawRect(Color,OriginX+X*Scale,OriginY+Y*Scale,W*Scale,H*Scale); }
void AAstraHUD::Border(float X,float Y,float W,float H,FLinearColor Color,float Thickness)
{ Box(X,Y,W,Thickness,Color);Box(X,Y+H-Thickness,W,Thickness,Color);Box(X,Y,Thickness,H,Color);Box(X+W-Thickness,Y,Thickness,H,Color); }
void AAstraHUD::Label(FString Text,float X,float Y,float Size,FLinearColor Color)
{DrawText(Text,Color,OriginX+X*Scale,OriginY+Y*Scale,GEngine?GEngine->GetMediumFont():nullptr,Size*Scale,false);}
void AAstraHUD::Hit(float X,float Y,float W,float H,FString Kind,int32 Index)
{ FHitBox HBox;HBox.Rect=FBox2D(FVector2D(X,Y),FVector2D(X+W,Y+H));HBox.Kind=MoveTemp(Kind);HBox.Index=Index;Hits.Add(MoveTemp(HBox)); }
void AAstraHUD::Button(FString Text,float X,float Y,float W,float H,FString Kind,int32 Index,bool Selected)
{
    const bool Hover=FBox2D(FVector2D(X,Y),FVector2D(X+W,Y+H)).IsInside(FVector2D(MX,MY));
    Box(X,Y,W,H,Selected?FLinearColor(.17f,.24f,.17f,1):Hover?FLinearColor(.11f,.15f,.16f,1):Surface);
    Border(X,Y,W,H,Selected?Accent:Edge);Label(Text,X+12,Y+(H-17)*.5f,.88f,Selected?Accent:Paper);Hit(X,Y,W,H,MoveTemp(Kind),Index);
}
void AAstraHUD::Icon(int32 Id,float X,float Y,float Size)
{
    if(Id==0)return;const FAstraItemDef& D=Astra::Def(Id);
    if(Atlas)
    {
        const float U=(D.TileSide%32+.01f)/32.f,V=(D.TileSide/32+.01f)/32.f;
        DrawTexture(Atlas,OriginX+X*Scale,OriginY+Y*Scale,Size*Scale,Size*Scale,U,V,.98f/32.f,.98f/32.f,FLinearColor::White,BLEND_Translucent);
    }
    else {Box(X+3,Y+3,Size-6,Size-6,D.Color);Border(X+3,Y+3,Size-6,Size-6,D.Color*.65f,2);}
    if(!D.bBlock)
    {
        if(D.Tool>0){Box(X+Size*.44f,Y+Size*.4f,Size*.12f,Size*.53f,FLinearColor(.35f,.18f,.065f));Box(X+Size*.15f,Y+Size*.21f,Size*.7f,Size*.19f,D.Color);}
        if(D.Use==TEXT("spawn_egg")){Border(X+Size*.28f,Y+Size*.1f,Size*.45f,Size*.78f,D.Color,3);Box(X+Size*.36f,Y+Size*.27f,Size*.2f,Size*.2f,D.Color*.4f);}
    }
}
void AAstraHUD::Slot(const FAstraStack& Stack,float X,float Y,float Size,FString Kind,int32 Index,bool Selected)
{
    const bool Hover=FBox2D(FVector2D(X,Y),FVector2D(X+Size,Y+Size)).IsInside(FVector2D(MX,MY))&&IsOpen();
    Box(X,Y,Size-2,Size-2,FLinearColor(.08f,.099f,.108f,.97f));Border(X,Y,Size-2,Size-2,Selected?Accent:Hover?Paper:Edge,Selected?2:1);
    if(!Stack.IsEmpty())
    {
        Icon(Stack.Id,X+7,Y+6,Size-16);
        if(Stack.Count>1){Label(FString::FromInt(Stack.Count),X+Size-26,Y+Size-22,.85f,FLinearColor::Black);Label(FString::FromInt(Stack.Count),X+Size-27,Y+Size-23,.85f);}
        const FAstraItemDef& D=Astra::Def(Stack.Id);
        if(D.Durability>0&&Stack.Wear>0){Box(X+5,Y+Size-8,Size-12,3,FLinearColor(.08f,.08f,.08f));Box(X+5,Y+Size-8,(Size-12)*(1-FMath::Clamp(float(Stack.Wear)/D.Durability,0.f,1.f)),3,Accent);}
        if(Stack.Enchantment>0) Border(X+3,Y+3,Size-8,Size-8,FLinearColor(.64f,.38f,1,.8f));
        if(Hover)HoverItem=Stack.Id;
    }
    Hit(X,Y,Size-2,Size-2,MoveTemp(Kind),Index);
}

void AAstraHUD::DrawHUD()
{
    Super::DrawHUD();AAstraCharacter* P=Player();if(!Canvas||!P)return;
    if(P->Inventory.Num()<41)P->Inventory.SetNum(41);
    if(!Atlas)Atlas=LoadObject<UTexture2D>(nullptr,TEXT("/Game/AstraMinecraft/Generated/Textures/T_Atlas.T_Atlas"));
    Scale=FMath::Clamp(FMath::Min(Canvas->ClipX/1200.f,Canvas->ClipY/850.f),.62f,1.8f);OriginX=OriginY=0;
    Hits.Reset();HoverItem=0;
    float RawX=0,RawY=0;if(PlayerOwner)PlayerOwner->GetMousePosition(RawX,RawY);MX=RawX/Scale;MY=RawY/Scale;
    const float SW=Canvas->ClipX/Scale,SH=Canvas->ClipY/Scale;
    if(!IsOpen()&&!P->bDead)
    {
        const float X=SW*.5f,Y=SH*.5f;
        Box(X-8,Y-1,16,2,FLinearColor(0,0,0,.6f));Box(X-1,Y-8,2,16,FLinearColor(0,0,0,.6f));
        Box(X-7,Y-.5f,14,1,Paper);Box(X-.5f,Y-7,1,14,Paper);
        if(P->MiningProgress>0){Box(X-30,Y+25,60,4,Ink);Box(X-30,Y+25,60*P->MiningProgress,4,Accent);}
        if(P->bTarget)if(AAstraWorld* W=AAstraWorld::Get(GetWorld()))
        {const FAstraItemDef& D=Astra::Def(W->GetBlock(P->TargetCell));if(D.Id){Box(X-160,34,320,35,FLinearColor(.025f,.035f,.04f,.66f));Label(D.Name,X-146,44,.9f,Paper);}}
    }
    DrawHotbar();
    AAstraWorld* W=AAstraWorld::Get(GetWorld());
    if(W)
    {
        int32 BossIndex=0;
        for(const AAstraMob* Mob:W->Mobs)if(IsValid(Mob)&&Mob->bBoss&&Mob->Health>0&&FVector::DistSquared(Mob->GetActorLocation(),P->GetActorLocation())<FMath::Square(20000.f)&&BossIndex<2)
        {
            FString Name=Mob->MobKey.Replace(TEXT("_"),TEXT(" "));Name=Name.ToUpper();const float Y=90+BossIndex*45;
            Label(Name,SW*.5f-220,Y-20,.9f,Paper);Box(SW*.5f-220,Y,440,10,Ink);Box(SW*.5f-219,Y+1,438*Mob->Health/FMath::Max(1.f,Mob->MaxHealth),8,FLinearColor(.66f,.27f,.79f));++BossIndex;
        }
        if(P->bDebug)
        {
            const FVector Pos=P->GetActorLocation()/100;const FIntVector Cell=Astra::Cell(P->GetActorLocation());
            Box(16,18,420,190,FLinearColor(.02f,.025f,.03f,.83f));
            Label(TEXT("ASTRA / VOXEL SANDBOX   UE 5.8"),28,28,1,Accent);
            Label(FString::Printf(TEXT("%.0f FPS  |  Chunks %d  |  Entities %d"),1/FMath::Max(GetWorld()->GetDeltaSeconds(),.001f),W->LoadedChunkCount(),W->EntityCount()),28,58,.9f);
            Label(FString::Printf(TEXT("XYZ  %.1f / %.1f / %.1f"),Pos.X,Pos.Y,Pos.Z),28,86,.9f);
            Label(FString::Printf(TEXT("Seed %d  |  Dimension %d"),W->Seed,W->Dimension),28,114,.9f);
            Label(TEXT("Biome: ")+W->Biome(Cell.X,Cell.Y),28,142,.9f);
            Label(TEXT("F4 mode   F5 dimension   T commands"),28,170,.86f,Muted);
        }
    }
    if(P->NoticeTime>0&&!IsOpen())
    {Box(SW*.5f-370,SH-140,740,32,FLinearColor(.035f,.045f,.05f,.83f));Label(P->Notice,SW*.5f-355,SH-132,.82f,Paper);}
    if(!P->bDebug&&!IsOpen()){Label(TEXT("E  Inventory    F4  Mode    F3  Info"),20,SH-31,.75f,FLinearColor(.9f,.93f,.85f,.7f));Label(P->bCreative?(P->bFlying?TEXT("CREATIVE / FLYING"):TEXT("CREATIVE")):TEXT("SURVIVAL / NORMAL"),20,22,.8f,Accent);}
    if(P->HurtFlash>0)Box(0,0,SW,SH,FLinearColor(.7f,.04f,.025f,P->HurtFlash*.25f));
    if(P->bUnderwater)Box(0,0,SW,SH,FLinearColor(.025f,.25f,.5f,.16f));
    if(bInventory||bPause||P->bDead)
    {
        Box(0,0,SW,SH,FLinearColor(.006f,.012f,.018f,.72f));OriginX=(Canvas->ClipX-1000*Scale)*.5f;OriginY=(Canvas->ClipY-720*Scale)*.5f;
        MX=(RawX-OriginX)/Scale;MY=(RawY-OriginY)/Scale;
        if(bPause||P->bDead)DrawPause();else Panel();
    }
    if(bCommand)
    {
        OriginX=OriginY=0;Box(22,SH-140,SW-44,108,Ink);Border(22,SH-140,SW-44,108,Edge);
        Label(TEXT("COMMAND / ADMIN"),38,SH-126,.8f,Accent);
        Label(Search+(FMath::Fmod(GetWorld()->GetTimeSeconds(),1.f)<.5f?TEXT("_"):TEXT("")),38,SH-96,1.15f);
        Label(TEXT("Enter execute / Esc close / /gamemode creative /give diamond 64 /summon ender_dragon /dimension end"),38,SH-58,.75f,Muted);
    }
}

void AAstraHUD::DrawHotbar()
{
    AAstraCharacter* P=Player();const float SW=Canvas->ClipX/Scale,SH=Canvas->ClipY/Scale;const float X=(SW-9*54)*.5f,Y=SH-64;
    Box(X-8,Y-8,9*54+14,66,FLinearColor(.027f,.038f,.042f,.92f));
    for(int32 I=0;I<9;++I){Slot(P->Inventory[I],X+I*54,Y,54,TEXT("hotbar"),I,I==P->SelectedSlot);Label(FString::FromInt(I+1),X+I*54+4,Y+3,.57f,Muted);}
    if(!P->Inventory[40].IsEmpty())Slot(P->Inventory[40],X-70,Y,54,TEXT("inventory"),40);
    if(!P->bCreative)
    {
        for(int32 I=0;I<10;++I)
        {
            const float HX=X+I*19,HY=Y-33;FLinearColor Col=P->Health>=I*2+2?FLinearColor(.86f,.22f,.22f):P->Health>I*2?FLinearColor(.55f,.19f,.16f):FLinearColor(.18f,.16f,.16f);
            Box(HX,HY+2,7,7,Col);Box(HX+8,HY+2,7,7,Col);Box(HX+2,HY+7,11,6,Col);Box(HX+5,HY+12,5,4,Col);
            const float FX=X+9*54-15-I*19;const FLinearColor Food=P->Hunger>I*2?FLinearColor(.77f,.51f,.24f):FLinearColor(.19f,.17f,.14f);Box(FX,HY+3,10,10,Food);Box(FX+7,HY+10,6,4,Food*.7f);
        }
        Box(X,Y-10,9*54-2,4,Ink);Box(X,Y-10,(9*54-2)*FMath::Fmod(P->XP,10.f)/10.f,4,Accent);
        Label(FString::FromInt(FMath::FloorToInt(P->XP/10)),X+235,Y-35,1,Accent);
        if(P->bUnderwater)for(int32 I=0;I<10;++I)Border(X+300+I*18,Y-58,12,12,P->Oxygen>I*2?FLinearColor(.45f,.79f,1):FLinearColor(.12f,.2f,.25f),2);
        int32 Armor=0;for(int32 I=36;I<40;++I)if(!P->Inventory[I].IsEmpty())Armor+=Astra::Def(P->Inventory[I].Id).Tier;
        if(Armor>0)Label(FString::Printf(TEXT("ARMOR %d"),Armor),X,Y-58,.68f,Muted);
    }
    const FAstraItemDef& D=Astra::Def(P->Selected().Id);
    if(D.Id&&!IsOpen())Label(D.Name,X+165,Y-89,.92f,Paper);
}

void AAstraHUD::Panel()
{
    Box(0,0,1000,720,Ink);Border(0,0,1000,720,Edge,2);Box(0,0,1000,4,Accent);
    AAstraCharacter* P=Player();
    Label(TEXT("A S T R A"),28,23,1.2f,Accent);
    Label(P->bCreative&&Station.IsEmpty()?TEXT("CREATIVE COLLECTION"):Station.IsEmpty()?TEXT("SURVIVAL INVENTORY"):Station.Replace(TEXT("_"),TEXT(" ")).ToUpper(),240,25,1.12f,Paper);
    Button(TEXT("Close  [E / Esc]"),826,18,151,35,TEXT("close"));
    if(P->bCreative&&Station.IsEmpty())DrawCreative();else DrawSurvival();
    if(HoverItem&&CursorStack.IsEmpty())
    {
        const FAstraItemDef& D=Astra::Def(HoverItem);float X=FMath::Min(MX+20,680.f),Y=FMath::Min(MY+22,646.f);
        Box(X,Y,304,66,FLinearColor(.019f,.027f,.033f,.99f));Border(X,Y,304,66,Accent);
        Label(D.Name,X+11,Y+10,.93f,Paper);Label(D.Key,X+11,Y+36,.73f,Muted);
    }
    if(!CursorStack.IsEmpty()) {Icon(CursorStack.Id,MX-18,MY-18,38);Label(FString::FromInt(CursorStack.Count),MX+9,MY+13,.8f);}
}

void AAstraHUD::Refilter()
{
    const FString Filter=Category+TEXT("|")+Search+TEXT("|")+Station;
    if(Filter==LastFilter)return;LastFilter=Filter;FilteredItems.Reset();FilteredRecipes.Reset();Page=RecipePage=0;
    for(const FAstraItemDef& D:Astra::Items())if(D.Id&&(Category==TEXT("All Items")||Category==TEXT("Search")||D.Category==Category)&&(Search.IsEmpty()||D.Name.Contains(Search)||D.Key.Contains(Search)))FilteredItems.Add(D.Id);
    const TArray<FAstraRecipe>& R=Astra::Recipes();
    for(int32 I=0;I<R.Num();++I)if(StationAllows(R[I])&&(Search.IsEmpty()||R[I].Name.Contains(Search)||R[I].Output.Contains(Search)))FilteredRecipes.Add(I);
}

void AAstraHUD::DrawCreative()
{
    static const TCHAR* Tabs[]={TEXT("All Items"),TEXT("Building Blocks"),TEXT("Colored Blocks"),TEXT("Natural Blocks"),TEXT("Functional Blocks"),TEXT("Redstone Blocks"),TEXT("Tools & Utilities"),TEXT("Combat"),TEXT("Food & Drinks"),TEXT("Ingredients"),TEXT("Spawn Eggs")};
    Label(TEXT("COLLECTIONS"),28,83,.73f,Muted);
    for(int32 I=0;I<UE_ARRAY_COUNT(Tabs);++I)Button(Tabs[I],24,120+I*38,199,33,TEXT("category"),I,Category==Tabs[I]);
    Box(250,78,725,39,Surface);Border(250,78,725,39,bSearchFocused?Accent:Edge);
    Label(Search.IsEmpty()?TEXT("Search every block, item or mob..."):Search+(bSearchFocused?TEXT("_"):TEXT("")),264,88,.95f,Search.IsEmpty()?Muted:Paper);Hit(250,78,725,39,TEXT("search"),0);
    Refilter();Page=FMath::Clamp(Page,0,FMath::Max(0,(FilteredItems.Num()-45+8)/9));
    for(int32 I=0;I<45;++I)
    {const int32 Index=Page*9+I;const int32 Id=FilteredItems.IsValidIndex(Index)?FilteredItems[Index]:0;Slot(FAstraStack(Id,1),252+(I%9)*76,137+(I/9)*76,72,TEXT("catalog"),Index);}
    const float Rows=FMath::Max(5.f,FMath::CeilToFloat(FilteredItems.Num()/9.f));Box(945,139,8,374,Surface);Box(945,139+Page/Rows*374,8,FMath::Max(20.f,5/Rows*374),Accent);
    Label(FString::Printf(TEXT("%d items  |  Mouse wheel to scroll  |  Shift-click equips"),FilteredItems.Num()),253,532,.8f,Muted);
    Button(TEXT("Previous"),251,558,112,30,TEXT("page"),-5);Button(TEXT("Next"),372,558,112,30,TEXT("page"),5);
    Label(TEXT("HOTBAR"),252,607,.72f,Muted);
    for(int32 I=0;I<9;++I)Slot(Player()->Inventory[I],252+I*76,632,68,TEXT("inventory"),I,I==Player()->SelectedSlot);
    Button(TEXT("Destroy carried item"),24,632,199,36,TEXT("destroy"));
    Label(TEXT("Click take  /  Right-click one"),25,684,.65f,Muted);
}

bool AAstraHUD::StationAllows(const FAstraRecipe& R) const
{
    const FString S=R.Station.ToLower();
    if(Station.Contains(TEXT("furnace"))||Station==TEXT("smoker"))return S==TEXT("furnace")||S==TEXT("smelting")||S==Station;
    if(Station==TEXT("brewing_stand"))return S==TEXT("brewing_stand")||S==TEXT("brewing");
    if(Station==TEXT("smithing_table"))return S==TEXT("smithing_table")||S==TEXT("smithing");
    if(Station==TEXT("stonecutter"))return S==TEXT("stonecutter")||S==TEXT("inventory")||S==TEXT("crafting_table");
    if(S.IsEmpty()||S==TEXT("inventory")||S==TEXT("hand")||S==TEXT("2x2"))return true;
    return Station==TEXT("crafting_table")&&(S==TEXT("crafting_table")||S==TEXT("crafting")||S==TEXT("3x3"));
}

void AAstraHUD::DrawSurvival()
{
    AAstraCharacter* P=Player();AAstraWorld* W=AAstraWorld::Get(GetWorld());
    const bool Chest=Station==TEXT("chest"),Furnace=Station.Contains(TEXT("furnace"))||Station==TEXT("smoker");
    if(Chest&&W)
    {
        Label(TEXT("CONTAINER STORAGE"),30,92,.8f,Muted);TArray<FAstraStack>& Slots=W->Container(StationCell);
        for(int32 I=0;I<Slots.Num()&&I<27;++I)Slot(Slots[I],30+(I%9)*57,124+(I/9)*57,55,TEXT("container"),I);
        Label(TEXT("Shift-click transfers a stack"),30,307,.76f,Muted);
    }
    else if(Furnace)
    {
        Label(TEXT("FUELLED SMELTING"),30,92,.85f,Accent);Label(TEXT("Choose a recipe on the right."),30,130,.94f);
        Label(TEXT("Consumes ingredients + coal / charcoal / planks."),30,163,.75f,Muted);
        Box(35,212,470,22,Surface);if(FurnaceRecipe>=0){Box(36,213,468*(1-FurnaceTimer/8.f),20,FLinearColor(.98f,.51f,.16f));Label(TEXT("SMELTING..."),35,249,.82f,Accent);}else Label(TEXT("Furnace ready. Eight seconds per batch."),35,249,.82f,Muted);
    }
    else if(Station==TEXT("enchanting_table")||Station==TEXT("anvil"))
    {
        Label(Station==TEXT("anvil")?TEXT("REPAIR EQUIPMENT"):TEXT("ENCHANT EQUIPMENT"),30,93,.9f,Accent);
        Slot(P->Selected(),35,143,90,TEXT("inventory"),P->SelectedSlot,true);
        Label(TEXT("Selected hotbar item"),145,147,.87f);Label(Station==TEXT("anvil")?TEXT("Cost: 1 iron ingot + 1 XP level"):TEXT("Cost: 3 lapis lazuli + 3 XP levels"),145,183,.77f,Muted);
        Button(Station==TEXT("anvil")?TEXT("Repair selected item"):TEXT("Enchant selected item"),35,263,360,43,TEXT("enchant"));
    }
    else
    {
        const int32 Grid=Station==TEXT("crafting_table")?3:2;
        Label(Grid==3?TEXT("3 x 3 CRAFTING"):TEXT("2 x 2 CRAFTING"),30,92,.83f,Muted);
        for(int32 I=0;I<Grid*Grid;++I)Slot(CraftSlots[I],30+(I%Grid)*58,126+(I/Grid)*58,56,TEXT("craftslot"),I);
        const int32 Recipe=GridRecipe();Label(TEXT(" > "),236,174,1.2f,Accent);
        Slot(Recipe>=0?FAstraStack(Astra::Find(Astra::Recipes()[Recipe].Output),Astra::Recipes()[Recipe].Count):FAstraStack(),291,151,82,TEXT("craftoutput"),Recipe);
        Label(TEXT("Recipe book also crafts from inventory."),30,319,.77f,Muted);
    }
    Label(TEXT("INVENTORY"),30,365,.78f,Muted);
    for(int32 I=9;I<36;++I)Slot(P->Inventory[I],30+((I-9)%9)*57,393+((I-9)/9)*57,55,TEXT("inventory"),I);
    Label(TEXT("HOTBAR"),30,579,.73f,Muted);
    for(int32 I=0;I<9;++I)Slot(P->Inventory[I],30+I*57,607,55,TEXT("inventory"),I,I==P->SelectedSlot);
    Label(TEXT("ARMOR"),574,606,.68f,Muted);
    for(int32 I=36;I<40;++I)Slot(P->Inventory[I],575+(I-36)*55,632,51,TEXT("inventory"),I);
    Label(TEXT("OFFHAND"),817,606,.68f,Muted);Slot(P->Inventory[40],823,632,51,TEXT("inventory"),40);
    DrawRecipes(577,84);
    Label(TEXT("Left-click move / Right-click split / Shift-click quick transfer / Q drops carried stack"),30,689,.73f,Muted);
}

void AAstraHUD::DrawRecipes(float X,float Y)
{
    Label(TEXT("RECIPE BOOK"),X,Y,.8f,Accent);Box(X,Y+30,392,35,Surface);Border(X,Y+30,392,35,bSearchFocused?Accent:Edge);
    Label(Search.IsEmpty()?TEXT("Search recipes..."):Search+(bSearchFocused?TEXT("_"):TEXT("")),X+10,Y+39,.87f,Search.IsEmpty()?Muted:Paper);Hit(X,Y+30,392,35,TEXT("search"),0);
    Refilter();RecipePage=FMath::Clamp(RecipePage,0,FMath::Max(0,FilteredRecipes.Num()-7));
    for(int32 I=0;I<7&&FilteredRecipes.IsValidIndex(RecipePage+I);++I)
    {
        int32 Idx=FilteredRecipes[RecipePage+I];const FAstraRecipe& R=Astra::Recipes()[Idx];const bool Available=Player()->CanCraft(R);
        const float RY=Y+83+I*52;Box(X,RY,392,47,Available?FLinearColor(.09f,.16f,.10f):Surface);Border(X,RY,392,47,Available?FLinearColor(.31f,.43f,.25f):Edge);
        Icon(Astra::Find(R.Output),X+6,RY+6,34);Label(Astra::Def(Astra::Find(R.Output)).Name+FString::Printf(TEXT(" x%d"),R.Count),X+48,RY+7,.83f,Available?Paper:Muted);
        FString Ingredients;for(const auto& Part:R.Ingredients){if(!Ingredients.IsEmpty())Ingredients+=TEXT(", ");Ingredients+=FString::FromInt(Part.Value)+TEXT(" ")+Astra::Def(Astra::Find(Part.Key)).Name;}
        if(Ingredients.Len()>49)Ingredients=Ingredients.Left(46)+TEXT("...");Label(Ingredients,X+48,RY+28,.60f,Muted);Hit(X,RY,392,47,TEXT("recipe"),Idx);
    }
    Button(TEXT("Previous"),X,Y+459,121,29,TEXT("recipepage"),-7);Button(TEXT("Next"),X+134,Y+459,120,29,TEXT("recipepage"),7);
    Label(FString::Printf(TEXT("%d recipes | Shift-click: craft up to 16"),FilteredRecipes.Num()),X,Y+501,.68f,Muted);
}

int32 AAstraHUD::GridRecipe() const
{
    TMap<int32,int32> Grid;
    for(const FAstraStack& S:CraftSlots)if(!S.IsEmpty())Grid.FindOrAdd(S.Id)+=S.Count;
    if(Grid.IsEmpty())return -1;
    const TArray<FAstraRecipe>& Recipes=Astra::Recipes();
    for(int32 I=0;I<Recipes.Num();++I)
    {
        const FAstraRecipe& R=Recipes[I];if(!StationAllows(R)||Grid.Num()!=R.Ingredients.Num())continue;
        bool Match=true;for(const auto& Part:R.Ingredients){const int32* N=Grid.Find(Astra::Find(Part.Key));if(!N||*N<Part.Value){Match=false;break;}}
        if(Match)return I;
    }
    return -1;
}


void AAstraHUD::DrawPause()
{
    AAstraCharacter* P=Player();Box(200,100,600,520,Ink);Border(200,100,600,520,Edge,2);Box(200,100,600,4,P->bDead?FLinearColor(.8f,.2f,.18f):Accent);
    Label(P->bDead?TEXT("YOU DIED"):TEXT("A S T R A"),260,148,2,P->bDead?FLinearColor(.92f,.32f,.25f):Accent);
    Label(P->bDead?TEXT("Your items remain where you fell."):TEXT("A world of your own. One block at a time."),260,201,.9f,Muted);
    Button(P->bDead?TEXT("Respawn"):TEXT("Return to game"),260,254,480,48,P->bDead?TEXT("respawn"):TEXT("close"));
    if(P->bDead){Label(TEXT("Respawn at your bed or the world spawn."),260,336,.9f,Muted);Label(TEXT("Return to the place of death to recover your items."),260,371,.85f,Muted);return;}
    Button(P->bCreative?TEXT("Start Survival / clears Creative inventory"):TEXT("Switch to Creative"),260,315,480,45,TEXT("mode"));
    Button(TEXT("Save world"),260,373,233,43,TEXT("save"));Button(TEXT("Commands"),508,373,232,43,TEXT("command"));
    if(P->bCreative)
    {Button(TEXT("Overworld"),260,431,150,40,TEXT("dimension"),0);Button(TEXT("Nether"),425,431,150,40,TEXT("dimension"),1);Button(TEXT("The End"),590,431,150,40,TEXT("dimension"),2);}
    Label(TEXT("WASD move | Ctrl sprint | Shift sneak | Space jump"),260,503,.8f,Muted);
    Label(TEXT("LMB mine / attack | RMB use / place | E inventory"),260,531,.8f,Muted);
    Label(TEXT("F4 mode | F5 dimension | T commands | F3 debug"),260,559,.8f,Muted);
}
void AAstraHUD::MoveStack(FAstraStack& D,bool Right)
{
    if(CursorStack.IsEmpty())
    {if(Right&&!D.IsEmpty()){CursorStack=D;CursorStack.Count=(D.Count+1)/2;D.Count-=CursorStack.Count;if(D.IsEmpty())D=FAstraStack();}else{CursorStack=D;D=FAstraStack();}return;}
    if(D.IsEmpty()){D=CursorStack;if(Right){D.Count=1;--CursorStack.Count;}else CursorStack=FAstraStack();}
    else if(D.Id==CursorStack.Id&&D.Wear==CursorStack.Wear&&D.Enchantment==CursorStack.Enchantment)
    {const int32 N=FMath::Min(Right?1:CursorStack.Count,Astra::Def(D.Id).StackSize-D.Count);D.Count+=N;CursorStack.Count-=N;}
    else if(!Right)Swap(D,CursorStack);
    if(CursorStack.IsEmpty())CursorStack=FAstraStack();
}
void AAstraHUD::Click(bool Right)
{
    AAstraCharacter* P=Player();AAstraWorld* W=AAstraWorld::Get(GetWorld());if(!P||!W)return;
    float X=0,Y=0;PlayerOwner->GetMousePosition(X,Y);const FVector2D Mouse((X-OriginX)/Scale,(Y-OriginY)/Scale);
    const bool Shift=PlayerOwner->IsInputKeyDown(EKeys::LeftShift)||PlayerOwner->IsInputKeyDown(EKeys::RightShift);
    for(int32 I=Hits.Num()-1;I>=0;--I)
    {
        const FHitBox H=Hits[I];if(!H.Rect.IsInside(Mouse))continue;
        if(H.Kind!=TEXT("search"))bSearchFocused=false;
        if(H.Kind==TEXT("close")){Close();return;}
        if(H.Kind==TEXT("search")){bSearchFocused=true;return;}
        if(H.Kind==TEXT("category"))
        {static const TCHAR* Tabs[]={TEXT("All Items"),TEXT("Building Blocks"),TEXT("Colored Blocks"),TEXT("Natural Blocks"),TEXT("Functional Blocks"),TEXT("Redstone Blocks"),TEXT("Tools & Utilities"),TEXT("Combat"),TEXT("Food & Drinks"),TEXT("Ingredients"),TEXT("Spawn Eggs")};Category=Tabs[H.Index];Page=0;Search.Empty();LastFilter.Empty();return;}
        if(H.Kind==TEXT("page")){Page+=H.Index;return;}if(H.Kind==TEXT("recipepage")){RecipePage+=H.Index;return;}
        if(H.Kind==TEXT("catalog")&&FilteredItems.IsValidIndex(H.Index))
        {const int32 Id=FilteredItems[H.Index];FAstraStack S(Id,Right?1:Astra::Def(Id).StackSize);if(Shift){P->Selected()=S;P->RefreshHeld();}else CursorStack=S;return;}
        if(H.Kind==TEXT("destroy")){CursorStack=FAstraStack();if(Shift)P->Selected()=FAstraStack();return;}
        if(H.Kind==TEXT("inventory"))
        {
            FAstraStack& S=P->Inventory[H.Index];
            if(Shift&&!S.IsEmpty())
            {
                if(Station==TEXT("chest")){TArray<FAstraStack>& C=W->Container(StationCell);for(FAstraStack& Slot:C)if(Slot.IsEmpty()){Slot=S;S=FAstraStack();return;}}
                else {const int32 Begin=H.Index<9?9:0,End=H.Index<9?36:9;for(int32 J=Begin;J<End;++J)if(P->Inventory[J].IsEmpty()){P->Inventory[J]=S;S=FAstraStack();return;}}
            }
            if(H.Index>=36&&H.Index<40&&!CursorStack.IsEmpty()&&Astra::Def(CursorStack.Id).Use!=TEXT("armor")&&Astra::Def(CursorStack.Id).Key!=TEXT("elytra"))return;
            MoveStack(S,Right);P->RefreshHeld();return;
        }
        if(H.Kind==TEXT("container")){FAstraStack& S=W->Container(StationCell)[H.Index];if(Shift){FAstraStack Copy=S;S=FAstraStack();const int32 Left=P->AddItem(Copy);if(Left>0){Copy.Count=Left;S=Copy;}}else MoveStack(S,Right);return;}
        if(H.Kind==TEXT("craftslot")){MoveStack(CraftSlots[H.Index],Right);return;}
        if(H.Kind==TEXT("craftoutput")&&H.Index>=0)
        {
            const FAstraRecipe& R=Astra::Recipes()[H.Index];const int32 Output=Astra::Find(R.Output);if(!CursorStack.IsEmpty()&&(CursorStack.Id!=Output||CursorStack.Count+R.Count>Astra::Def(Output).StackSize))return;for(const auto& Part:R.Ingredients){int32 Count=Part.Value;for(FAstraStack& S:CraftSlots)if(S.Id==Astra::Find(Part.Key)&&Count>0){int32 N=FMath::Min(Count,S.Count);S.Count-=N;Count-=N;if(S.IsEmpty())S=FAstraStack();}}
            if(CursorStack.IsEmpty())CursorStack=FAstraStack(Output,R.Count);else CursorStack.Count+=R.Count;P->Notify(TEXT("Crafted ")+Astra::Def(Output).Name);return;
        }
        if(H.Kind==TEXT("recipe")){RunRecipe(H.Index,Shift?16:1);return;}
        if(H.Kind==TEXT("enchant")){Enchant();return;}
        if(H.Kind==TEXT("respawn")){P->Respawn();return;}
        if(H.Kind==TEXT("mode")){P->SetCreative(!P->bCreative);return;}
        if(H.Kind==TEXT("save")){W->Save();P->Notify(TEXT("World saved"));Close();return;}
        if(H.Kind==TEXT("dimension")){Close();W->Travel(H.Index,P);return;}
        if(H.Kind==TEXT("command")){OpenCommand();return;}
    }
    bSearchFocused=false;
}
void AAstraHUD::RunRecipe(int32 Index,int32 Times)
{
    if(!Astra::Recipes().IsValidIndex(Index))return;AAstraCharacter* P=Player();const FAstraRecipe& R=Astra::Recipes()[Index];
    if(!StationAllows(R))return;
    if(!P->CanCraft(R)){P->Notify(TEXT("Missing ingredients. Recipe requirements are listed below the item."));return;}
    const bool Furnace=Station.Contains(TEXT("furnace"))||Station==TEXT("smoker");
    if(Furnace)
    {
        if(FurnaceRecipe>=0){P->Notify(TEXT("A batch is already smelting"));return;}
        const TArray<FAstraStack> Before=P->Inventory;
        bool Fuel=P->ConsumeItem(Astra::Find(TEXT("coal")),1)||P->ConsumeItem(Astra::Find(TEXT("charcoal")),1);
        if(!Fuel)for(const FAstraItemDef& D:Astra::Items())if(D.Key.EndsWith(TEXT("_planks"))&&P->ConsumeItem(D.Id,1)){Fuel=true;break;}
        if(!Fuel){P->Notify(TEXT("Add coal, charcoal or planks to your inventory for fuel"));return;}
        for(const auto& Part:R.Ingredients)if(!P->ConsumeItem(Astra::Find(Part.Key),Part.Value)){P->Inventory=Before;P->Notify(TEXT("Fuel and ingredients overlap; add more material"));return;}
        FurnaceRecipe=Index;FurnaceTimer=8;FurnaceCell=StationCell;FurnaceStation=Station;P->Notify(TEXT("Smelting started. Output is collected after eight seconds."));return;
    }
    if(Station==TEXT("brewing_stand"))
    {const TArray<FAstraStack> Before=P->Inventory;if(!P->ConsumeItem(Astra::Find(TEXT("blaze_powder")),1)){P->Notify(TEXT("Brewing requires blaze powder fuel"));return;}if(!P->Craft(R,Times))P->Inventory=Before;return;}
    P->Craft(R,Times);
}
void AAstraHUD::Enchant()
{
    AAstraCharacter* P=Player();FAstraStack& S=P->Selected();if(S.IsEmpty())return;
    if(Station==TEXT("anvil"))
    {if(Astra::Def(S.Id).Durability<=0){P->Notify(TEXT("Select damaged equipment"));return;}if(P->XP<10||!P->ConsumeItem(Astra::Find(TEXT("iron_ingot")),1)){P->Notify(TEXT("Requires one iron ingot and one XP level"));return;}P->XP-=10;S.Wear=0;P->Notify(TEXT("Equipment repaired"));return;}
    if(Astra::Def(S.Id).Durability<=0){P->Notify(TEXT("Select a tool, weapon or armor piece in your hotbar"));return;}
    if(P->XP<30||!P->ConsumeItem(Astra::Find(TEXT("lapis_lazuli")),3)){P->Notify(TEXT("Requires three lapis and three XP levels"));return;}
    P->XP-=30;S.Enchantment=FMath::RandRange(1,5);static const TCHAR* Names[]={TEXT(""),TEXT("Sharpness / Efficiency I"),TEXT("Sharpness / Efficiency II"),TEXT("Unbreaking"),TEXT("Fortune"),TEXT("Silk Touch")};P->Notify(FString(TEXT("Enchanted: "))+Names[S.Enchantment]);
}
void AAstraHUD::Tick(float Dt)
{
    Super::Tick(Dt);
    if(FurnaceRecipe>=0&&!bPause)
    {
        FurnaceTimer-=Dt;
        if(FurnaceTimer<=0)
        {
            const FAstraRecipe& R=Astra::Recipes()[FurnaceRecipe];
            if(AAstraWorld* W=AAstraWorld::Get(GetWorld()))
            {
                FAstraStack Out(Astra::Find(R.Output),R.Count);
                if(AAstraCharacter* P=Player()){const int32 Left=P->AddItem(Out);if(Left>0){Out.Count=Left;W->Drop(P->GetActorLocation()+P->GetActorForwardVector()*180,Out);}P->XP+=1;P->Notify(TEXT("Smelting complete: ")+Astra::Def(Out.Id).Name);W->Sound(TEXT("ui"),P->GetActorLocation());}
            }
            FurnaceRecipe=-1;
        }
    }
}
bool AAstraHUD::HandleKey(FKey Key,EInputEvent Event)
{
    if(Event==IE_Released)return false;
    if(Key==EKeys::LeftShift||Key==EKeys::RightShift||Key==EKeys::LeftControl||Key==EKeys::RightControl)return false;
    if(Event!=IE_Pressed&&Event!=IE_Repeat)return true;
    if(Key==EKeys::Escape){if(!Player()||!Player()->bDead)Close();return true;}
    if(Key==EKeys::LeftMouseButton){Click(false);return true;}
    if(Key==EKeys::RightMouseButton){Click(true);return true;}
    if(Key==EKeys::MouseScrollUp||Key==EKeys::MouseScrollDown)
    {const int32 D=Key==EKeys::MouseScrollUp?-1:1;if(Player()->bCreative&&Station.IsEmpty())Page+=D;else RecipePage+=D;return true;}
    if(bSearchFocused||bCommand)
    {
        if(Key==EKeys::Enter){if(bCommand){const FString Command=Search;Close();Player()->ExecuteCommand(Command);}else bSearchFocused=false;return true;}
        if(Key==EKeys::BackSpace){if(!Search.IsEmpty())Search.LeftChopInline(1);LastFilter.Empty();return true;}
        const bool Ctrl=PlayerOwner->IsInputKeyDown(EKeys::LeftControl)||PlayerOwner->IsInputKeyDown(EKeys::RightControl);
        if(Ctrl&&Key==EKeys::A){Search.Empty();LastFilter.Empty();return true;}
        const bool Shift=PlayerOwner->IsInputKeyDown(EKeys::LeftShift)||PlayerOwner->IsInputKeyDown(EKeys::RightShift);
        FString Character;const FString K=Key.GetFName().ToString();
        if(K.Len()==1)Character=Shift?K.ToUpper():K.ToLower();
        else if(Key==EKeys::SpaceBar)Character=TEXT(" ");else if(Key==EKeys::Underscore)Character=TEXT("_");else if(Key==EKeys::Hyphen)Character=Shift?TEXT("_"):TEXT("-");
        else if(Key==EKeys::Slash)Character=TEXT("/");else if(Key==EKeys::Period)Character=TEXT(".");
        else {const FKey Digits[]={EKeys::Zero,EKeys::One,EKeys::Two,EKeys::Three,EKeys::Four,EKeys::Five,EKeys::Six,EKeys::Seven,EKeys::Eight,EKeys::Nine};for(int32 I=0;I<10;++I)if(Key==Digits[I])Character=FString::FromInt(I);}
        if(!Character.IsEmpty()&&Search.Len()<140){Search+=Character;LastFilter.Empty();}return true;
    }
    if(Key==EKeys::E){Close();return true;}
    if(Key==EKeys::Q&&!CursorStack.IsEmpty()){if(AAstraWorld* W=AAstraWorld::Get(GetWorld()))W->Drop(Player()->GetActorLocation()+Player()->GetActorForwardVector()*180,CursorStack);CursorStack=FAstraStack();return true;}
    if(Key==EKeys::F4){Player()->SetCreative(!Player()->bCreative);return true;}
    return true;
}
