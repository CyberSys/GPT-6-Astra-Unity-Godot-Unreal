#include "AstraMob.h"
#include "Algo/Reverse.h"
#include "AstraGeometry.h"
#include "AstraWorld.h"
#include "AstraCharacter.h"
#include "Components/BoxComponent.h"
#include "Components/SceneComponent.h"
#include "Kismet/GameplayStatics.h"
#include "Engine/World.h"
#include "Materials/MaterialInterface.h"

namespace
{
    enum EFamily{Humanoid,Quadruped,Creeper,Spider,Floating,SmallAnimal,Dragon,Wither};
    struct FSpecies
    {
        const TCHAR* Key;int32 Family;FColor Color,Accent;float Health,Speed,Damage;bool Hostile,Flying,Aquatic;float Scale;int32 XP;
    };
    const TArray<FSpecies>& Species()
    {
        static const TArray<FSpecies> S={
            {TEXT("pig"),Quadruped,{217,130,139},{129,66,74},10,120,0,false,false,false,1,2},
            {TEXT("cow"),Quadruped,{77,52,39},{219,210,186},10,110,0,false,false,false,1.12f,3},
            {TEXT("sheep"),Quadruped,{222,216,198},{92,72,55},8,110,0,false,false,false,1,2},
            {TEXT("chicken"),SmallAnimal,{229,219,190},{170,47,27},4,95,0,false,false,false,1,1},
            {TEXT("villager"),Humanoid,{159,108,70},{99,66,46},20,95,0,false,false,false,1,0},
            {TEXT("horse"),Quadruped,{129,77,35},{44,32,24},30,240,0,false,false,false,1.45f,3},
            {TEXT("wolf"),Quadruped,{180,179,167},{82,78,70},20,200,4,false,false,false,.9f,3},
            {TEXT("iron_golem"),Humanoid,{199,197,175},{65,116,59},100,125,12,false,false,false,1.4f,10},
            {TEXT("zombie"),Humanoid,{75,126,65},{43,113,119},20,135,3,true,false,false,1,5},
            {TEXT("skeleton"),Humanoid,{197,193,166},{91,84,67},20,150,4,true,false,false,1,5},
            {TEXT("creeper"),Creeper,{83,144,57},{24,46,20},20,145,0,true,false,false,1,5},
            {TEXT("spider"),Spider,{43,32,28},{188,29,22},16,210,3,true,false,false,1,5},
            {TEXT("enderman"),Humanoid,{28,23,36},{180,63,229},40,230,7,false,false,false,1.5f,5},
            {TEXT("slime"),Floating,{108,183,75},{44,90,27},16,120,3,true,false,false,1,4},
            {TEXT("witch"),Humanoid,{158,122,88},{88,46,108},26,120,5,true,false,false,1,5},
            {TEXT("drowned"),Humanoid,{62,129,115},{58,84,81},20,125,3,true,false,false,1,5},
            {TEXT("ghast"),Floating,{215,218,208},{100,106,108},10,150,6,true,true,false,1.8f,5},
            {TEXT("blaze"),Floating,{223,152,28},{255,88,7},20,145,5,true,true,false,1,10},
            {TEXT("piglin"),Humanoid,{171,117,91},{106,66,39},16,150,5,false,false,false,1,5},
            {TEXT("zombified_piglin"),Humanoid,{131,148,94},{150,75,72},20,155,5,false,false,false,1,5},
            {TEXT("hoglin"),Quadruped,{145,91,70},{53,37,30},40,200,6,true,false,false,1.35f,5},
            {TEXT("magma_cube"),Floating,{58,24,19},{255,112,7},20,135,5,true,false,false,1,5},
            {TEXT("wither_skeleton"),Humanoid,{58,57,55},{129,131,126},20,175,6,true,false,false,1.25f,5},
            {TEXT("strider"),Quadruped,{176,47,46},{208,183,149},20,105,0,false,false,false,1,3},
            {TEXT("shulker"),Floating,{127,77,144},{231,203,112},30,0,4,true,false,false,1,5},
            {TEXT("ender_dragon"),Dragon,{36,31,44},{115,74,139},200,950,12,true,true,false,1,500},
            {TEXT("wither"),Wither,{37,40,42},{136,199,204},300,245,8,true,true,false,1,100},
            {TEXT("end_crystal"),Floating,{213,79,216},{255,180,253},5,0,0,false,false,false,1,0},
            {TEXT("cat"),Quadruped,{183,141,78},{83,65,45},10,185,2,false,false,false,.6f,2},
            {TEXT("fox"),Quadruped,{203,100,30},{242,218,178},10,190,2,false,false,false,.75f,2},
            {TEXT("goat"),Quadruped,{224,215,192},{64,57,44},10,180,3,false,false,false,1.05f,3},
            {TEXT("donkey"),Quadruped,{123,108,86},{45,42,37},25,190,0,false,false,false,1.2f,3},
            {TEXT("llama"),Quadruped,{199,176,136},{92,72,55},30,145,2,false,false,false,1.3f,3},
            {TEXT("camel"),Quadruped,{191,144,74},{117,80,36},32,195,0,false,false,false,1.65f,3},
            {TEXT("mooshroom"),Quadruped,{156,33,30},{230,216,193},10,100,0,false,false,false,1.12f,3},
            {TEXT("panda"),Quadruped,{215,214,193},{27,29,26},20,95,5,false,false,false,1.3f,3},
            {TEXT("polar_bear"),Quadruped,{228,230,209},{76,86,79},30,175,6,false,false,false,1.4f,4},
            {TEXT("rabbit"),SmallAnimal,{172,141,106},{245,224,192},3,170,0,false,false,false,.75f,1},
            {TEXT("frog"),SmallAnimal,{169,111,51},{238,200,125},10,120,0,false,false,false,.85f,1},
            {TEXT("turtle"),SmallAnimal,{69,128,64},{173,184,86},30,55,0,false,false,true,1,2},
            {TEXT("bee"),SmallAnimal,{228,176,38},{54,43,24},10,170,2,false,true,false,.7f,2},
            {TEXT("allay"),SmallAnimal,{54,178,213},{177,244,243},20,185,0,false,true,false,.65f,2},
            {TEXT("bat"),SmallAnimal,{69,45,39},{119,68,57},6,200,0,false,true,false,.65f,1},
            {TEXT("parrot"),SmallAnimal,{187,43,39},{43,118,188},6,160,0,false,true,false,.7f,1},
            {TEXT("squid"),Floating,{43,84,111},{135,165,175},10,90,0,false,false,true,.8f,1},
            {TEXT("glow_squid"),Floating,{40,150,155},{93,241,207},10,90,0,false,false,true,.8f,1},
            {TEXT("cod"),SmallAnimal,{154,144,116},{192,177,144},3,130,0,false,false,true,.6f,1},
            {TEXT("salmon"),SmallAnimal,{165,67,62},{118,140,113},3,145,0,false,false,true,.75f,1},
            {TEXT("pufferfish"),SmallAnimal,{209,179,53},{126,112,40},3,85,2,false,false,true,.65f,1},
            {TEXT("axolotl"),SmallAnimal,{219,136,162},{174,60,113},14,105,2,false,false,true,.65f,2},
            {TEXT("copper_golem"),Humanoid,{162,101,58},{80,150,125},30,120,3,false,false,false,.65f,4},
            {TEXT("snow_golem"),Humanoid,{223,231,231},{194,112,28},4,110,1,false,false,false,.95f,2},
            {TEXT("warden"),Humanoid,{29,61,63},{50,190,185},500,200,20,true,false,false,1.6f,20},
            {TEXT("creaking"),Humanoid,{96,92,66},{233,155,41},40,210,5,true,false,false,1.35f,5},
            {TEXT("guardian"),Floating,{60,130,117},{215,114,54},30,145,6,true,false,true,1,5},
            {TEXT("ravager"),Quadruped,{101,96,84},{54,50,43},100,180,12,true,false,false,1.8f,20},
            {TEXT("pillager"),Humanoid,{135,141,129},{85,70,62},24,155,4,true,false,false,1,5},
            {TEXT("vindicator"),Humanoid,{132,141,128},{55,73,87},24,170,8,true,false,false,1,5},
            {TEXT("evoker"),Humanoid,{137,143,129},{47,41,40},24,140,6,true,false,false,1,10},
            {TEXT("husk"),Humanoid,{135,121,77},{118,106,62},20,140,3,true,false,false,1,5},
            {TEXT("stray"),Humanoid,{168,186,183},{91,114,123},20,150,4,true,false,false,1,5},
            {TEXT("bogged"),Humanoid,{97,120,75},{91,99,57},16,130,4,true,false,false,1,5},
            {TEXT("phantom"),SmallAnimal,{62,84,115},{109,193,132},20,300,6,true,true,false,1.2f,5},
            {TEXT("silverfish"),SmallAnimal,{115,117,114},{67,68,64},8,150,1,true,false,false,.55f,3},
            {TEXT("endermite"),SmallAnimal,{80,42,97},{175,69,183},8,155,2,true,false,false,.55f,3},
            {TEXT("sulfur_cube"),Floating,{196,169,41},{231,210,93},20,105,2,false,false,false,1,4}
        };return S;
    }
    bool OneOf(const FString& Key,std::initializer_list<const TCHAR*> Names){for(const TCHAR* N:Names)if(Key==N)return true;return false;}
    FLinearColor Shade(FLinearColor C,float Factor){return FLinearColor(C.R*Factor,C.G*Factor,C.B*Factor,C.A);}
}

TArray<FString> AAstraMob::MobKeys(){TArray<FString> Result;for(const FSpecies& S:Species())Result.Add(S.Key);return Result;}

AAstraMob::AAstraMob()
{
    PrimaryActorTick.bCanEverTick=true;PrimaryActorTick.TickInterval=.025f;
    RootComponent=CreateDefaultSubobject<USceneComponent>(TEXT("CreatureOrigin"));
    Collider=CreateDefaultSubobject<UBoxComponent>(TEXT("CreatureHitVolume"));Collider->SetupAttachment(RootComponent);
    Collider->SetCollisionEnabled(ECollisionEnabled::QueryOnly);Collider->SetCollisionObjectType(ECC_Pawn);
    Collider->SetCollisionResponseToAllChannels(ECR_Ignore);Collider->SetCollisionResponseToChannel(ECC_Visibility,ECR_Block);
}

void AAstraMob::Init(FString Key,AAstraWorld* InWorld)
{
    MobKey=Key.ToLower();VoxelWorld=InWorld;Home=GetActorLocation();Random.Initialize(GetUniqueID()*7919);
    const FSpecies* SpeciesDef=&Species()[0];for(const FSpecies& S:Species())if(MobKey==S.Key){SpeciesDef=&S;break;}
    const FSpecies& S=*SpeciesDef;Family=S.Family;Health=MaxHealth=S.Health;Speed=S.Speed;Damage=S.Damage;bHostile=S.Hostile;bFlying=S.Flying;bAquatic=S.Aquatic;ModelScale=S.Scale;Experience=S.XP;
    BaseColor=FLinearColor::FromSRGBColor(S.Color);AccentColor=FLinearColor::FromSRGBColor(S.Accent);bBoss=Family==Dragon||Family==Wither;bStationary=MobKey==TEXT("end_crystal")||MobKey==TEXT("shulker");
    SkinMaterial=LoadObject<UMaterialInterface>(nullptr,TEXT("/Game/AstraMinecraft/Generated/Materials/M_Entity.M_Entity"));GlowMaterial=LoadObject<UMaterialInterface>(nullptr,TEXT("/Game/AstraMinecraft/Generated/Materials/M_EntityGlow.M_EntityGlow"));
    if(InWorld){if(!SkinMaterial)SkinMaterial=InWorld->EntityMaterial;if(!GlowMaterial)GlowMaterial=InWorld->GlowMaterial;}
    BodyHeight=(Family==Quadruped?130:Family==SmallAnimal?65:Family==Floating?140:180)*ModelScale;
    if(MobKey==TEXT("enderman"))BodyHeight=290;if(Family==Dragon)BodyHeight=700;if(Family==Wither)BodyHeight=300;
    Collider->SetBoxExtent(FVector(Family==Dragon?410:Family==Quadruped?75*ModelScale:42*ModelScale,Family==Dragon?220:40*ModelScale,BodyHeight*.5f));Collider->SetRelativeLocation(FVector(0,0,BodyHeight*.5f));
    BuildModel();DecisionClock=Random.FRandRange(.05f,.5f);SpecialClock=Family==Dragon?0.f:Random.FRandRange(1,3);
    if(bFlying&&Family!=Dragon)SetActorLocation(Home+FVector(0,0,180));
    if(Family==Dragon){if(VoxelWorld&&VoxelWorld->Dimension==2)Home=FVector(50,50,(VoxelWorld->Height(0,0)+1)*100.f+1700);else if(VoxelWorld)Home.Z=VoxelWorld->SafeSpawn(Home).Z-96+1700;else Home.Z+=1700;SetActorLocation(Home+FVector(1600,0,0));}
}

UProceduralMeshComponent* AAstraMob::Geometry(FName Name,FVector Position,FAstraGeometry& Data,int32 Motion,float Phase,bool Glow,USceneComponent* Parent)
{
    UProceduralMeshComponent* Mesh=NewObject<UProceduralMeshComponent>(this);Mesh->SetupAttachment(Parent?Parent:RootComponent.Get());Mesh->SetCollisionEnabled(ECollisionEnabled::NoCollision);Mesh->SetCastShadow(true);Mesh->RegisterComponent();Mesh->SetRelativeLocation(Position);Data.Upload(Mesh,Glow?GlowMaterial.Get():SkinMaterial.Get());Meshes.Add(Mesh);FPart Part;Part.Mesh=Mesh;Part.Name=Name;Part.Base=Position;Part.Motion=Motion;Part.Phase=Phase;Parts.Add(Part);return Mesh;
}
UProceduralMeshComponent* AAstraMob::Piece(FName Name,FVector Position,FVector Size,FLinearColor Color,int32 Motion,float Phase,bool Glow,int32 Shape,USceneComponent* Parent)
{
    FAstraGeometry G;if(Shape==1)G.Ellipsoid(FVector::ZeroVector,Size,Color);else G.Box(FVector::ZeroVector,Size,Color,FMath::Min3(Size.X,Size.Y,Size.Z)*.14f);return Geometry(Name,Position,G,Motion,Phase,Glow,Parent);
}

void AAstraMob::BuildModel()
{
    switch(Family){case Quadruped:BuildQuadruped();break;case Creeper:BuildCreeper();break;case Spider:BuildSpider();break;case Floating:BuildFloating();break;case SmallAnimal:BuildSmallAnimal();break;case Dragon:BuildDragon();break;case Wither:BuildWither();break;default:BuildHumanoid();break;}
    if(Family!=Dragon&&Family!=Wither)for(FPart& P:Parts)if(P.Mesh->GetAttachParent()==RootComponent){P.Base*=ModelScale;P.Mesh->SetRelativeLocation(P.Base);P.Mesh->SetRelativeScale3D(FVector(ModelScale));}
    for(FPart& P:Parts)P.Rotation=P.Mesh->GetRelativeRotation();
}

void AAstraMob::BuildQuadruped()
{
    const bool Horse=OneOf(MobKey,{TEXT("horse"),TEXT("donkey"),TEXT("llama"),TEXT("camel")});
    const bool Feline=OneOf(MobKey,{TEXT("cat"),TEXT("fox"),TEXT("wolf")});
    const bool Bovine=OneOf(MobKey,{TEXT("cow"),TEXT("mooshroom"),TEXT("goat"),TEXT("ravager")});
    const bool Big=OneOf(MobKey,{TEXT("panda"),TEXT("polar_bear"),TEXT("ravager"),TEXT("hoglin")});
    const float Leg=Horse?72:Feline?41:Big?47:38;
    Piece(TEXT("Barrel"),FVector(-8,0,Leg+31),FVector(Horse?116:Big?122:108,Big?76:62,Horse?69:Big?70:62),BaseColor,0,0,false,1);
    Piece(TEXT("BackPlate"),FVector(-18,0,Leg+53),FVector(90,57,28),Shade(BaseColor,.83f));
    if(Horse)Piece(TEXT("Neck"),FVector(49,0,Leg+62),FVector(40,36,77),BaseColor,7);
    UProceduralMeshComponent* Head=Piece(TEXT("Head"),FVector(Horse?65:65,0,Horse?Leg+100:Leg+46),FVector(Horse?56:Big?64:47,Horse?35:Big?53:45,Horse?52:Big?48:44),BaseColor,7);
    const FLinearColor Black(.009f,.007f,.006f),White(.68f,.64f,.52f);
    Piece(TEXT("Muzzle"),FVector(27,0,-7),FVector(Horse?34:Feline?26:27,Horse?30:32,22),Feline?AccentColor:Shade(BaseColor,.83f),0,0,false,0,Head);
    if(MobKey==TEXT("pig")||MobKey==TEXT("hoglin")){
        Piece(TEXT("Snout"),FVector(39,0,-6),FVector(8,28,20),AccentColor,0,0,false,0,Head);
        for(int32 S:{-1,1})Piece(TEXT("Nostril"),FVector(44,S*7,-4),FVector(2,5,6),Black,0,0,false,0,Head);
    }
    for(int32 S:{-1,1}){
        Piece(TEXT("EyeSocket"),FVector(15,S*(Horse?17:23),9),FVector(14,4,14),Shade(AccentColor,.52f),0,0,false,0,Head);
        Piece(TEXT("EyeWhite"),FVector(18,S*(Horse?19:25),10),FVector(8,3,9),White,0,0,false,0,Head);
        Piece(TEXT("Pupil"),FVector(20,S*(Horse?21:27),10),FVector(4,2,7),Black,0,0,false,0,Head);
        auto* Ear=Piece(TEXT("Ear"),FVector(Horse?-8:0,S*22,Horse?40:29),FVector(Horse?15:20,13,Horse?(MobKey==TEXT("donkey")?46:30):22),BaseColor,0,0,false,0,Head);
        Ear->SetRelativeRotation(FRotator(0,0,S*(Feline?13:30)));
        Piece(TEXT("EarInterior"),FVector(8,0,0),FVector(2,7,Horse?18:12),AccentColor,0,0,false,0,Ear);
    }
    for(int32 X:{-1,1})for(int32 Y:{-1,1}){
        auto* Upper=Piece(TEXT("Leg"),FVector(X*39,Y*23,Leg-2),FVector(Big?24:18,Big?23:17,Leg*.72f),BaseColor,1,(X*Y>0?0:PI));
        Piece(TEXT("Shin"),FVector(2,0,-Leg*.44f),FVector(15,15,Leg*.7f),Shade(BaseColor,.91f),0,0,false,0,Upper);
        Piece(TEXT("Hoof"),FVector(6,0,-Leg*.77f),FVector(Feline?22:21,19,12),AccentColor,0,0,false,0,Upper);
    }
    if(Feline||Horse){
        FAstraGeometry G;G.Loft({FVector(0,0,0),FVector(-30,0,8),FVector(-56,0,24),FVector(-70,0,47)},{FVector2D(7,8),FVector2D(6,7),FVector2D(5,5),FVector2D(2,2)},Horse?AccentColor:BaseColor);
        Geometry(TEXT("Tail"),FVector(-60,0,Leg+40),G,4);
    }else{
        Piece(TEXT("Tail"),FVector(-68,0,Leg+25),FVector(28,9,11),AccentColor,4);
    }
    if(Bovine||MobKey==TEXT("hoglin")){
        for(int32 S:{-1,1}){FAstraGeometry G;G.Loft({FVector(0,0,0),FVector(-9,S*8,19),FVector(-20,S*12,36)},{FVector2D(7,7),FVector2D(5,5),FVector2D(.8f,.8f)},FLinearColor(.67f,.60f,.43f));Geometry(TEXT("Horn"),FVector(-8,S*24,24),G,0,0,false,Head);}
    }
    if(MobKey==TEXT("hoglin")){
        for(int32 S:{-1,1}){FAstraGeometry G;G.Spike(FVector(30,S*25,-12),FVector(42,S*33,18),6,White);Geometry(TEXT("Tusk"),FVector::ZeroVector,G,0,0,false,Head);}
        for(int32 i=0;i<7;++i)Piece(TEXT("Bristle"),FVector(-42+i*12,0,Leg+73),FVector(10,15,24-i*2),AccentColor);
    }
    if(MobKey==TEXT("cow")||MobKey==TEXT("mooshroom")){
        for(int32 S:{-1,1})for(int32 i=0;i<4;++i)Piece(TEXT("HidePatch"),FVector(-43+i*24,S*30,Leg+33+(i%2)*14),FVector(18,4,22),AccentColor);
        Piece(TEXT("Udder"),FVector(-21,0,Leg-1),FVector(31,26,17),FLinearColor(.55f,.24f,.24f));
    }
    if(MobKey==TEXT("sheep")){
        for(int32 X=-2;X<=2;++X)for(int32 Y=-1;Y<=1;++Y)Piece(TEXT("WoolCurls"),FVector(X*21,Y*22,Leg+55),FVector(31,32,33),Shade(BaseColor,.90f+.04f*((X+Y+5)%3)),0,0,false,1);
        for(int32 S:{-1,1})for(int32 X=-2;X<=2;++X)Piece(TEXT("Fleece"),FVector(X*21,S*28,Leg+31),FVector(28,26,42),BaseColor,0,0,false,1);
    }
    if(MobKey==TEXT("mooshroom"))for(int32 i=0;i<3;++i){Piece(TEXT("MushroomStem"),FVector(-33+i*30,(i%2?18:-12),Leg+82),FVector(10,10,24),White);Piece(TEXT("MushroomCap"),FVector(-33+i*30,(i%2?18:-12),Leg+97),FVector(37,35,17),FLinearColor(.64f,.028f,.02f));}
    if(Horse){for(int32 i=0;i<5;++i)Piece(TEXT("Mane"),FVector(22,0,Leg+40+i*17),FVector(16,28,24),AccentColor);}
    if(MobKey==TEXT("camel"))Piece(TEXT("Hump"),FVector(-20,0,Leg+84),FVector(58,51,55),BaseColor,0,0,false,1);
    if(MobKey==TEXT("panda")){
        for(int32 S:{-1,1})Piece(TEXT("PandaEar"),FVector(-10,S*26,25),FVector(20,14,22),AccentColor,0,0,false,1,Head);
        Piece(TEXT("BlackShoulder"),FVector(32,0,Leg+30),FVector(32,80,65),AccentColor,0,0,false,1);
    }
    if(MobKey==TEXT("strider")){
        Piece(TEXT("StriderSaddle"),FVector(0,0,Leg+62),FVector(81,61,13),FLinearColor(.27f,.12f,.045f));
        for(int32 S:{-1,1})for(int32 i=0;i<4;++i){FAstraGeometry G;G.Spike(FVector(20-i*16,S*27,12),FVector(30-i*21,S*59,21),2,AccentColor);Geometry(TEXT("Whisker"),FVector::ZeroVector,G,0,0,false,Head);}
    }
}

void AAstraMob::BuildHumanoid()
{
    const bool Skeleton=OneOf(MobKey,{TEXT("skeleton"),TEXT("wither_skeleton"),TEXT("stray"),TEXT("bogged")});
    const bool Enderman=MobKey==TEXT("enderman");
    const bool Golem=OneOf(MobKey,{TEXT("iron_golem"),TEXT("copper_golem"),TEXT("warden"),TEXT("creaking")});
    const bool Villager=OneOf(MobKey,{TEXT("villager"),TEXT("witch"),TEXT("pillager"),TEXT("vindicator"),TEXT("evoker")});
    const bool Piglin=MobKey.Contains(TEXT("piglin"));
    const float Hip=Enderman?89:81,Chest=Enderman?126:117;
    FLinearColor Pants=Skeleton?BaseColor:Enderman?BaseColor:MobKey==TEXT("zombie")?FLinearColor(.07f,.055f,.15f):Shade(AccentColor,.62f);
    if(MobKey==TEXT("snow_golem")){
        Piece(TEXT("SnowLower"),FVector(0,0,40),FVector(73,73,78),BaseColor,0,0,false,1);Piece(TEXT("SnowUpper"),FVector(0,0,100),FVector(53,54,62),BaseColor,0,0,false,1);
        auto* Head=Piece(TEXT("PumpkinHead"),FVector(0,0,147),FVector(52,52,46),AccentColor,7);
        for(int32 S:{-1,1})Piece(TEXT("PumpkinEye"),FVector(27,S*12,7),FVector(3,10,12),FLinearColor(.018f,.009f,.002f),0,0,false,0,Head);
        Piece(TEXT("PumpkinGrin"),FVector(27,0,-11),FVector(3,28,8),FLinearColor(.025f,.01f,0),0,0,false,0,Head);
        for(int32 S:{-1,1}){FAstraGeometry G;G.Loft({FVector(0,S*23,108),FVector(1,S*58,121),FVector(12,S*81,134)},{FVector2D(4,4),FVector2D(3,3),FVector2D(2,2)},FLinearColor(.18f,.09f,.025f));Geometry(TEXT("StickArm"),FVector::ZeroVector,G,2,S);}
        for(int32 i=0;i<3;++i)Piece(TEXT("CoalButton"),FVector(32-i*4,0,45+i*24),FVector(7,8,8),FLinearColor(.015f,.016f,.015f));return;
    }
    if(Skeleton){
        Piece(TEXT("Spine"),FVector(0,0,112),FVector(15,15,66),BaseColor);
        for(int32 i=0;i<5;++i)for(int32 S:{-1,1}){
            FAstraGeometry G;G.Loft({FVector(0,S*6,0),FVector(8,S*22,0),FVector(19,S*21,-5),FVector(23,S*4,-7)},{FVector2D(3,4),FVector2D(3,4),FVector2D(3,4),FVector2D(3,4)},BaseColor,6);Geometry(TEXT("Rib"),FVector(0,0,132-i*9),G);
        }
        Piece(TEXT("Pelvis"),FVector(0,0,Hip),FVector(26,41,17),BaseColor);
    }else{
        Piece(TEXT("Torso"),FVector(0,0,Chest),FVector(Golem?59:Enderman?29:39,Golem?76:Enderman?40:55,Golem?71:Enderman?53:59),Golem||Enderman?BaseColor:AccentColor);
        Piece(TEXT("Waist"),FVector(0,0,Hip+4),FVector(Golem?42:33,Golem?58:46,21),Golem?Shade(BaseColor,.76f):Pants);
        if(!Enderman){Piece(TEXT("Collar"),FVector(1,0,144),FVector(35,42,9),Shade(AccentColor,.60f));Piece(TEXT("Belt"),FVector(2,0,89),FVector(41,56,8),FLinearColor(.065f,.039f,.016f));Piece(TEXT("Buckle"),FVector(24,0,89),FVector(4,12,10),FLinearColor(.65f,.42f,.11f));}
    }
    auto* Head=Piece(TEXT("Head"),FVector(0,0,164),FVector(45,44,43),BaseColor,7);
    const FLinearColor Dark(.012f,.009f,.012f),Bone(.74f,.7f,.56f);
    for(int32 S:{-1,1}){
        Piece(TEXT("Brow"),FVector(24,S*11,8),FVector(5,17,7),Shade(BaseColor,.62f),0,0,false,0,Head);
        Piece(TEXT("Socket"),FVector(24,S*11,2),FVector(4,15,Skeleton?13:8),Dark,0,0,false,0,Head);
        if(!Skeleton)Piece(TEXT("Eye"),FVector(27,S*11,3),FVector(3,Enderman?14:7,Enderman?5:5),Enderman?AccentColor:MobKey==TEXT("warden")?AccentColor:FLinearColor(.62f,.67f,.49f),0,0,Enderman||MobKey==TEXT("warden"),0,Head);
        if(!Enderman&&!Skeleton)Piece(TEXT("Pupil"),FVector(29,S*10,3),FVector(2,3,5),Dark,0,0,false,0,Head);
    }
    Piece(TEXT("Jaw"),FVector(8,0,-20),FVector(32,37,9),Shade(BaseColor,.84f),0,0,false,0,Head);
    Piece(TEXT("Mouth"),FVector(25,0,-12),FVector(3,23,4),Dark,0,0,false,0,Head);
    if(Skeleton){for(int32 i=-2;i<=2;++i)Piece(TEXT("Teeth"),FVector(27,i*5,-14),FVector(4,3,7),Bone,0,0,false,0,Head);Piece(TEXT("NasalCavity"),FVector(24,0,-3),FVector(4,5,9),Dark,0,0,false,0,Head);}
    if(Villager||Golem)Piece(TEXT("Nose"),FVector(28,0,-4),FVector(17,12,29),Shade(BaseColor,.77f),0,0,false,0,Head);
    if(Villager){
        Piece(TEXT("CoatHem"),FVector(-2,0,77),FVector(46,58,26),AccentColor);
        for(int32 i=0;i<4;++i)Piece(TEXT("TunicSeam"),FVector(22,0,99+i*11),FVector(3,4,7),Shade(AccentColor,.55f));
        if(MobKey==TEXT("villager")){Piece(TEXT("FeltHatBrim"),FVector(0,0,26),FVector(66,66,8),FLinearColor(.40f,.26f,.07f),0,0,false,0,Head);Piece(TEXT("FeltHatCrown"),FVector(0,0,35),FVector(43,45,21),FLinearColor(.48f,.32f,.095f),0,0,false,0,Head);}
    }
    if(Piglin){
        Piece(TEXT("PigSnout"),FVector(30,0,-5),FVector(20,25,18),Shade(BaseColor,.8f),0,0,false,0,Head);
        for(int32 S:{-1,1}){auto* Ear=Piece(TEXT("PigEar"),FVector(-2,S*28,14),FVector(13,20,22),BaseColor,0,0,false,0,Head);Ear->SetRelativeRotation(FRotator(0,0,S*25));FAstraGeometry G;G.Spike(FVector(32,S*17,-14),FVector(34,S*17,2),4,Bone);Geometry(TEXT("PiglinTusk"),FVector::ZeroVector,G,0,0,false,Head);}
        Piece(TEXT("ShoulderArmor"),FVector(0,-37,137),FVector(45,22,29),FLinearColor(.49f,.30f,.07f));
    }
    if(MobKey==TEXT("witch")){
        Piece(TEXT("HatBrim"),FVector(0,0,25),FVector(77,70,7),AccentColor,0,0,false,0,Head);
        FAstraGeometry G;G.Loft({FVector(0,0,28),FVector(-3,0,52),FVector(-12,0,80),FVector(-23,1,97)},{FVector2D(29,29),FVector2D(20,20),FVector2D(9,9),FVector2D(1,1)},Shade(AccentColor,.62f),6);Geometry(TEXT("WitchHat"),FVector::ZeroVector,G,0,0,false,Head);
        Piece(TEXT("EmeraldHatPin"),FVector(25,0,40),FVector(5,13,13),FLinearColor(.035f,.7f,.23f),0,0,true,0,Head);
    }
    for(int32 S:{-1,1}){
        auto* Leg=Piece(TEXT("Leg"),FVector(0,S*(Golem?22:14),Hip-13),FVector(Skeleton?10:Enderman?9:Golem?23:21,Skeleton?10:Enderman?9:Golem?27:21,42),Pants,1,S>0?0:PI);
        Piece(TEXT("Shin"),FVector(0,0,-34),FVector(Skeleton?9:Enderman?8:19,Skeleton?9:Enderman?8:19,35),Pants,0,0,false,0,Leg);
        Piece(TEXT("Foot"),FVector(8,0,-53),FVector(Skeleton?24:Enderman?21:29,Skeleton?13:Enderman?11:23,13),Skeleton||Enderman?BaseColor:Shade(Pants,.72f),0,0,false,0,Leg);
        auto* Arm=Piece(TEXT("Arm"),FVector(0,S*(Golem?49:Enderman?30:38),137),FVector(Skeleton?10:Enderman?9:Golem?28:20,Skeleton?10:Enderman?9:Golem?26:20,Golem?50:42),Skeleton||Enderman||Golem?BaseColor:AccentColor,2,S>0?0:PI);
        Piece(TEXT("Forearm"),FVector(3,0,Golem?-38:-33),FVector(Skeleton?9:Enderman?8:Golem?23:18,Skeleton?9:Enderman?8:Golem?26:18,Enderman?55:39),BaseColor,0,0,false,0,Arm);
        Piece(TEXT("Hand"),FVector(7,0,Enderman?-66:-54),FVector(Skeleton?15:Enderman?14:Golem?27:20,Skeleton?12:Enderman?12:Golem?28:20,18),BaseColor,0,0,false,0,Arm);
        if(Golem){Piece(TEXT("ShoulderPlate"),FVector(0,0,9),FVector(34,34,22),Shade(BaseColor,1.1f),0,0,false,0,Arm);for(int32 i=0;i<3;++i)Piece(TEXT("Knuckle"),FVector(18,(i-1)*8,-55),FVector(6,6,10),Shade(BaseColor,.6f),0,0,false,0,Arm);}
        if((Skeleton||MobKey==TEXT("pillager"))&&S==1){
            FAstraGeometry Bow;Bow.Loft({FVector(7,0,-83),FVector(32,0,-70),FVector(44,0,-47),FVector(32,0,-23),FVector(7,0,-11)},{FVector2D(3,3),FVector2D(4,4),FVector2D(4,4),FVector2D(4,4),FVector2D(3,3)},FLinearColor(.27f,.12f,.035f),6);Bow.Box(FVector(7,0,-47),FVector(1.2f,1.2f,73),Bone,.1f);Geometry(TEXT("Bow"),FVector::ZeroVector,Bow,0,0,false,Arm);
        }
        if((Piglin||MobKey==TEXT("vindicator")||MobKey==TEXT("wither_skeleton"))&&S==-1){Piece(TEXT("WeaponHandle"),FVector(15,0,-66),FVector(7,7,33),FLinearColor(.15f,.065f,.023f),0,0,false,0,Arm);Piece(TEXT("Blade"),FVector(15,0,-103),FVector(8,14,50),Piglin?FLinearColor(.85f,.56f,.10f):FLinearColor(.28f,.31f,.33f),0,0,false,0,Arm);}
    }
    if(MobKey==TEXT("iron_golem")||MobKey==TEXT("creaking"))for(int32 i=0;i<8;++i){Piece(TEXT("CreepingVine"),FVector(32,(i%3-1)*21,94+i*8),FVector(3,11,15),AccentColor);}
    if(MobKey==TEXT("copper_golem")){Piece(TEXT("LightningRod"),FVector(0,0,201),FVector(9,9,38),BaseColor);Piece(TEXT("CopperButton"),FVector(33,0,122),FVector(8,16,16),AccentColor);}
    if(MobKey==TEXT("warden")){
        for(int32 S:{-1,1}){FAstraGeometry G;G.Loft({FVector(-3,S*21,173),FVector(0,S*40,177),FVector(0,S*51,198),FVector(5,S*58,206)},{FVector2D(8,8),FVector2D(7,7),FVector2D(5,5),FVector2D(2,2)},AccentColor,8);Geometry(TEXT("SculkAntenna"),FVector::ZeroVector,G,5,S,true);}
        for(int32 i=0;i<4;++i)for(int32 S:{-1,1})Piece(TEXT("SoulRib"),FVector(31,S*18,98+i*12),FVector(7,27,7),AccentColor,5,i,true);
        Piece(TEXT("SoulHeart"),FVector(35,0,117),FVector(12,18,23),FLinearColor(.04f,.92f,.78f),5,0,true,1);
    }
    if(MobKey==TEXT("creaking")){
        for(int32 S:{-1,1}){FAstraGeometry G;G.Spike(FVector(-4,S*14,181),FVector(-21,S*45,228),7,BaseColor);G.Spike(FVector(-14,S*30,204),FVector(5,S*55,217),4,BaseColor);Geometry(TEXT("BranchAntler"),FVector::ZeroVector,G);}
        Piece(TEXT("CreakingEye"),FVector(27,0,169),FVector(5,31,5),AccentColor,5,0,true);
    }
    if(MobKey==TEXT("bogged"))for(int32 i=0;i<3;++i){Piece(TEXT("HeadMushroom"),FVector(i*13-12,8,31),FVector(16,17,10),FLinearColor(.47f,.21f,.13f),0,0,false,0,Head);}
}

void AAstraMob::BuildCreeper()
{
    Piece(TEXT("CreeperBody"),FVector(0,0,91),FVector(52,53,85),BaseColor);
    Piece(TEXT("ChestRidge"),FVector(28,0,104),FVector(9,40,58),Shade(BaseColor,.82f));
    auto* Head=Piece(TEXT("CreeperHead"),FVector(0,0,152),FVector(65,65,61),BaseColor,7);
    for(int32 S:{-1,1}){
        Piece(TEXT("BlackEye"),FVector(34,S*15,7),FVector(4,14,16),AccentColor,0,0,false,0,Head);
        Piece(TEXT("AngryBrow"),FVector(35,S*15,18),FVector(4,18,5),Shade(BaseColor,.58f),0,0,false,0,Head);
        Piece(TEXT("FaceJaw"),FVector(34,S*15,-20),FVector(4,9,17),AccentColor,0,0,false,0,Head);
    }
    Piece(TEXT("FaceNose"),FVector(35,0,-5),FVector(4,12,13),AccentColor,0,0,false,0,Head);
    Piece(TEXT("FaceMouth"),FVector(35,0,-14),FVector(4,38,9),AccentColor,0,0,false,0,Head);
    for(int32 X:{-1,1})for(int32 S:{-1,1}){auto* Foot=Piece(TEXT("Leg"),FVector(X*26,S*22,36),FVector(34,29,49),BaseColor,1,X*S>0?0:PI);Piece(TEXT("CreeperToe"),FVector(7,0,-21),FVector(39,31,12),Shade(BaseColor,.56f),0,0,false,0,Foot);}
    for(int32 i=0;i<20;++i){const float A=i*2.39996f;Piece(TEXT("DermalScale"),FVector(FMath::Cos(A)*28,FMath::Sin(A)*28,60+(i%7)*13),FVector(11,11,9),Shade(BaseColor,.68f+(i%4)*.11f));}
}

void AAstraMob::BuildSpider()
{
    Piece(TEXT("Abdomen"),FVector(-36,0,44),FVector(92,82,60),BaseColor,0,0,false,1);
    Piece(TEXT("Thorax"),FVector(20,0,39),FVector(55,51,43),Shade(BaseColor,.76f),0,0,false,1);
    auto* Head=Piece(TEXT("SpiderHead"),FVector(53,0,42),FVector(42,48,36),BaseColor,7);
    for(int32 S:{-1,1})for(int32 i=0;i<3;++i)Piece(TEXT("RubyEye"),FVector(23-i*3,S*(7+i*7),8-i*5),FVector(6,7-i,7-i),AccentColor,0,0,true,1,Head);
    for(int32 S:{-1,1}){FAstraGeometry G;G.Loft({FVector(18,S*12,-10),FVector(33,S*18,-17),FVector(33,S*10,-28)},{FVector2D(6,5),FVector2D(4,4),FVector2D(.6f,.6f)},FLinearColor(.40f,.32f,.22f));Geometry(TEXT("Fang"),FVector::ZeroVector,G,0,0,false,Head);}
    for(int32 S:{-1,1})for(int32 i=0;i<4;++i){
        FAstraGeometry G;G.Loft({FVector(0,0,0),FVector((i-1.5f)*18,S*35,20),FVector((i-1.5f)*35,S*65,9),FVector((i-1.5f)*41,S*82,-38)},{FVector2D(6,7),FVector2D(7,8),FVector2D(4,5),FVector2D(1.5f,2)},Shade(BaseColor,.82f+i*.04f),6);
        Geometry(TEXT("SpiderLeg"),FVector(23-i*17,S*20,39),G,3,i*PI*.5f+S);
    }
    for(int32 i=0;i<4;++i)Piece(TEXT("AbdomenRidge"),FVector(-64+i*16,0,68),FVector(9,57,8),Shade(BaseColor,1.25f));
}

void AAstraMob::BuildDragon()
{
    const FLinearColor Scale=BaseColor,Plate(.075f,.06f,.085f),Horn(.46f,.42f,.47f),Eye(.68f,.08f,.95f),Membrane(.075f,.028f,.096f);
    FAstraGeometry Torso;Torso.Loft({FVector(-285,0,200),FVector(-170,0,235),FVector(25,0,260),FVector(160,0,280),FVector(220,0,300)},{FVector2D(65,70),FVector2D(118,110),FVector2D(137,125),FVector2D(104,94),FVector2D(68,71)},Scale,14);Geometry(TEXT("DragonThorax"),FVector::ZeroVector,Torso);
    for(int32 i=0;i<8;++i){Piece(TEXT("VentralPlate"),FVector(-215+i*56,0,141+FMath::Sin(i*.32f)*24),FVector(68,126-i*3,20),Plate);FAstraGeometry G;G.Spike(FVector(-240+i*57,0,305+FMath::Sin(i*.37f)*75),FVector(-281+i*57,0,365+FMath::Sin(i*.37f)*85),19,Plate);Geometry(TEXT("DorsalSpine"),FVector::ZeroVector,G);}
    for(int32 S:{-1,1})for(int32 i=0;i<7;++i)for(int32 r=0;r<3;++r){auto* P=Piece(TEXT("OverlappingScale"),FVector(-214+i*60,S*(111-r*17),210+r*40),FVector(70,13,45),Shade(Scale,.92f+((i+r)%3)*.13f));P->SetRelativeRotation(FRotator(0,0,S*(r*12)));}
    USceneComponent* NeckParent=RootComponent;
    for(int32 i=0;i<4;++i){FAstraGeometry G;float Radius=67-i*9;G.Loft({FVector(0,0,0),FVector(85,0,16),FVector(125,0,27)},{FVector2D(Radius,Radius),FVector2D(Radius-7,Radius-5),FVector2D(Radius-9,Radius-8)},Scale,10);G.Spike(FVector(42,0,Radius),FVector(20,0,Radius+43),12,Plate);auto* Neck=Geometry(TEXT("DragonNeck"),i==0?FVector(184,0,302):FVector(111,0,22),G,10,i*.75f,false,NeckParent);Piece(TEXT("NeckScute"),FVector(54,0,-Radius+6),FVector(75,Radius*1.4f,15),Plate,0,0,false,0,Neck);NeckParent=Neck;}
    FAstraGeometry Skull;Skull.Loft({FVector(-30,0,0),FVector(36,0,12),FVector(93,0,-3),FVector(164,0,-20)},{FVector2D(49,53),FVector2D(62,57),FVector2D(45,30),FVector2D(33,24)},Scale,10);auto* Head=Geometry(TEXT("DragonHead"),FVector(114,0,15),Skull,7,0,false,NeckParent);
    Piece(TEXT("DragonMuzzle"),FVector(133,0,-11),FVector(115,80,37),Shade(Scale,1.22f),0,0,false,0,Head);
    for(int32 S:{-1,1}){
        Piece(TEXT("EyeRecess"),FVector(44,S*54,15),FVector(59,8,29),FLinearColor(.003f,.002f,.008f),0,0,false,0,Head);
        Piece(TEXT("DragonEye"),FVector(49,S*59,16),FVector(35,7,13),Eye,5,S,true,0,Head);
        Piece(TEXT("EyeSlit"),FVector(49,S*64,16),FVector(5,3,16),FLinearColor(.007f,.001f,.016f),0,0,false,0,Head);
        Piece(TEXT("DragonBrow"),FVector(42,S*50,36),FVector(79,24,16),Plate,0,0,false,0,Head);
        Piece(TEXT("Nostril"),FVector(167,S*25,0),FVector(17,13,8),FLinearColor(.005f,.003f,.008f),0,0,false,0,Head);
        FAstraGeometry G;G.Loft({FVector(-10,S*39,40),FVector(-56,S*55,91),FVector(-113,S*59,134),FVector(-164,S*72,151)},{FVector2D(15,16),FVector2D(12,14),FVector2D(8,10),FVector2D(1,1)},Horn,8);G.Spike(FVector(14,S*46,-21),FVector(-44,S*85,-3),9,Plate);Geometry(TEXT("DragonHorn"),FVector::ZeroVector,G,0,0,false,Head);
    }
    auto* Jaw=Piece(TEXT("DragonJaw"),FVector(58,0,-39),FVector(161,76,23),Plate,11,0,false,0,Head);
    Piece(TEXT("MouthInterior"),FVector(34,0,15),FVector(100,51,5),FLinearColor(.22f,.025f,.12f),0,0,false,0,Jaw);
    for(int32 S:{-1,1})for(int32 i=0;i<6;++i){FAstraGeometry G;G.Spike(FVector(-6+i*25,S*33,11),FVector(1+i*25,S*32,31),5,Horn);Geometry(TEXT("DragonTeeth"),FVector::ZeroVector,G,0,0,false,Jaw);}
    USceneComponent* TailParent=RootComponent;
    for(int32 i=0;i<9;++i){float R=67-i*6.5f;FAstraGeometry G;G.Loft({FVector(0,0,0),FVector(-92,0,-9),FVector(-139,0,-13)},{FVector2D(R,R*.86f),FVector2D(R-5,R*.78f),FVector2D(FMath::Max(2.f,R-7),FMath::Max(2.f,R*.7f))},Scale,10);G.Spike(FVector(-45,0,R*.8f),FVector(-77,0,R*.8f+38-i*2),10-i*.7f,Plate);TailParent=Geometry(TEXT("DragonTail"),i==0?FVector(-264,0,210):FVector(-129,0,-12),G,9,i*.55f,false,TailParent);}
    for(int32 S:{-1,1}){
        FAstraGeometry Wing;
        TArray<FVector> Edge={FVector(0,0,0),FVector(63,S*310,75),FVector(21,S*615,109),FVector(-74,S*907,31),FVector(-348,S*1210,-136),FVector(-331,S*769,-184),FVector(-532,S*768,-183),FVector(-377,S*443,-148),FVector(-486,S*399,-164),FVector(-298,S*142,-61),FVector(-320,0,-62)};
        const FVector Hub(46,S*352,62);
        for(int32 i=2;i<Edge.Num()-1;++i){FLinearColor Col=Shade(Membrane,.76f+(i%3)*.15f);Wing.Face({Hub,Edge[i],Edge[i+1]},Col);Wing.Face({Edge[i+1],Edge[i],Hub},Col);}
        Wing.Face({Edge[0],Edge[1],Edge[10]},Membrane);Wing.Face({Edge[10],Edge[1],Edge[0]},Membrane);Wing.Face({Hub,Edge[10],Edge[9]},Membrane);Wing.Face({Edge[9],Edge[10],Hub},Membrane);
        Wing.Loft({Edge[0],Edge[1],Edge[2],Edge[3],Edge[4]},{FVector2D(35,31),FVector2D(23,22),FVector2D(17,15),FVector2D(10,9),FVector2D(2,2)},Plate,8);
        for(int32 Tip:{4,6,8,10})Wing.Loft({Hub,(Hub+Edge[Tip])*.5f+FVector(0,0,13),Edge[Tip]},{FVector2D(15,13),FVector2D(8,7),FVector2D(1.4f,1.4f)},Scale,6);
        Wing.Spike(Hub,Hub+FVector(66,S*23,107),15,Horn);
        Geometry(TEXT("DragonWing"),FVector(39,S*98,305),Wing,8,S);
        for(int32 X:{-1,1}){
            auto* Thigh=Piece(TEXT("DragonLeg"),FVector(X==1?125:-187,S*(X==1?72:92),212),FVector(X==1?73:101,68,104),Scale,1,X*S>0?0:PI, false,1);
            auto* Shin=Piece(TEXT("DragonShin"),FVector(X==1?18:-31,S*11,-72),FVector(46,45,108),Scale,0,0,false,0,Thigh);Shin->SetRelativeRotation(FRotator(X==1?-28:31,0,0));
            auto* Foot=Piece(TEXT("DragonFoot"),FVector(35,0,-55),FVector(95,61,31),Plate,0,0,false,0,Shin);
            for(int32 j=-1;j<=1;++j){FAstraGeometry G;G.Loft({FVector(35,j*20,0),FVector(68,j*23,-3),FVector(84,j*24,-19)},{FVector2D(9,9),FVector2D(5,6),FVector2D(1,1)},Horn,6);Geometry(TEXT("DragonClaw"),FVector::ZeroVector,G,0,0,false,Foot);}
        }
    }
}

void AAstraMob::BuildWither()
{
    const FLinearColor Bone(.13f,.145f,.15f),Eye(.32f,.79f,.91f);
    Piece(TEXT("WitherSpine"),FVector(0,0,131),FVector(31,35,193),Bone);
    Piece(TEXT("ShoulderYoke"),FVector(0,0,228),FVector(39,240,31),BaseColor);
    for(int32 i=0;i<6;++i)for(int32 S:{-1,1}){FAstraGeometry G;G.Loft({FVector(0,S*12,0),FVector(11,S*(51-i*3),8),FVector(34,S*(59-i*4),-9),FVector(43,S*(24-i*2),-21)},{FVector2D(6,7),FVector2D(6,7),FVector2D(5,6),FVector2D(2,3)},Bone,6);Geometry(TEXT("WitherRib"),FVector(0,0,202-i*24),G);}
    for(int32 S=-1;S<=1;++S){auto* Head=Piece(TEXT("WitherSkull"),FVector(S==0?9:0,S*105,S==0?287:261),FVector(S==0?77:61,S==0?77:62,S==0?77:64),BaseColor,7,S);
        for(int32 Side:{-1,1}){Piece(TEXT("SkullEyeSocket"),FVector(S==0?40:32,Side*(S==0?20:16),7),FVector(5,24,23),FLinearColor(.003f,.005f,.006f),0,0,false,0,Head);Piece(TEXT("WitherEye"),FVector(S==0?44:36,Side*(S==0?20:16),6),FVector(3,15,6),Eye,5,S,true,0,Head);}
        Piece(TEXT("NoseHole"),FVector(40,0,-5),FVector(5,11,14),FLinearColor(.003f,.004f,.004f),0,0,false,0,Head);Piece(TEXT("SkullJaw"),FVector(9,0,-33),FVector(56,63,13),Bone,11,S,false,0,Head);
        for(int32 i=-2;i<=2;++i)Piece(TEXT("WitherTeeth"),FVector(39,i*10,-24),FVector(7,6,12),Bone,0,0,false,0,Head);
        for(int32 i=0;i<3;++i)Piece(TEXT("SkullFracture"),FVector(1+i*9,0,39),FVector(7,5,4),FLinearColor(.25f,.28f,.29f),0,0,false,0,Head);
    }
    for(int32 i=0;i<5;++i)Piece(TEXT("WitherVertebra"),FVector(-9,0,37+i*35),FVector(43,48-i*3,15),Bone);
    FAstraGeometry Tail;Tail.Loft({FVector(0,0,46),FVector(-25,0,6),FVector(-66,0,-21),FVector(-90,0,-3)},{FVector2D(14,16),FVector2D(11,12),FVector2D(6,6),FVector2D(1,1)},BaseColor,8);Geometry(TEXT("WitherTail"),FVector::ZeroVector,Tail,9,0);
}

void AAstraMob::BuildFloating()
{
    const bool Cube=OneOf(MobKey,{TEXT("slime"),TEXT("magma_cube"),TEXT("sulfur_cube")});
    if(MobKey==TEXT("end_crystal")){
        Piece(TEXT("CrystalPedestal"),FVector(0,0,12),FVector(98,98,24),FLinearColor(.095f,.09f,.115f));
        FAstraGeometry Gem;Gem.Loft({FVector(0,0,-41),FVector(0,0,-20),FVector(0,0,20),FVector(0,0,44)},{FVector2D(1,1),FVector2D(27,27),FVector2D(27,27),FVector2D(1,1)},BaseColor,8);auto* Core=Geometry(TEXT("CrystalCore"),FVector(0,0,95),Gem,14,0,true);
        for(int32 S:{-1,1}){FAstraGeometry Cage;for(int32 i=0;i<4;++i){float A=i*PI*.5f, B=(i+1)*PI*.5f;Cage.Loft({FVector(FMath::Cos(A)*49,FMath::Sin(A)*49,-32),FVector(FMath::Cos(B)*49,FMath::Sin(B)*49,-32)},{FVector2D(3,3),FVector2D(3,3)},AccentColor,4);Cage.Loft({FVector(FMath::Cos(A)*49,FMath::Sin(A)*49,-32),FVector(FMath::Cos(A)*49,FMath::Sin(A)*49,32)},{FVector2D(3,3),FVector2D(3,3)},AccentColor,4);}auto* Frame=Geometry(TEXT("CrystalCage"),FVector::ZeroVector,Cage,14,S,true,Core);Frame->SetRelativeRotation(FRotator(S*45,S*30,0));}return;
    }
    if(MobKey==TEXT("blaze")){
        Piece(TEXT("BlazeCore"),FVector(0,0,93),FVector(36,36,66),AccentColor,5,0,true,1);auto* Head=Piece(TEXT("BlazeHead"),FVector(0,0,138),FVector(47,46,45),BaseColor,7);
        for(int32 S:{-1,1})Piece(TEXT("BlazeEye"),FVector(25,S*12,6),FVector(4,11,8),FLinearColor(.96f,.95f,.37f),0,0,true,0,Head);
        for(int32 r=0;r<3;++r)for(int32 i=0;i<4;++i){float P=i*PI*.5f+r*.5f;auto* Rod=Piece(TEXT("BlazeRod"),FVector(FMath::Cos(P)*(46+r*8),FMath::Sin(P)*(46+r*8),49+r*37),FVector(12,12,39),BaseColor,6,P+r*10);Piece(TEXT("RodCore"),FVector(0,0,0),FVector(13,13,13),AccentColor,5,P,true,0,Rod);}return;
    }
    if(MobKey==TEXT("shulker")){
        Piece(TEXT("ShulkerBase"),FVector(0,0,24),FVector(94,94,46),BaseColor);auto* Head=Piece(TEXT("ShulkerFace"),FVector(0,0,54),FVector(52,51,42),AccentColor,7);
        for(int32 S:{-1,1})Piece(TEXT("ShulkerEye"),FVector(28,S*13,3),FVector(4,11,14),FLinearColor(.015f,.015f,.012f),0,0,false,0,Head);
        auto* Lid=Piece(TEXT("ShulkerLid"),FVector(0,0,79),FVector(99,99,49),BaseColor,13);
        for(int32 S:{-1,1})for(int32 i=0;i<4;++i)Piece(TEXT("ShellBand"),FVector(0,S*50,-15+i*10),FVector(95,3,3),Shade(BaseColor,.72f),0,0,false,0,Lid);return;
    }
    if(Cube){
        auto* Body=Piece(TEXT("GelBody"),FVector(0,0,55),FVector(99,99,103),BaseColor,16);
        Piece(TEXT("GelCore"),FVector(0,0,-4),FVector(59,62,65),Shade(BaseColor,.64f),0,0,false,0,Body);
        for(int32 S:{-1,1})Piece(TEXT("CubeEye"),FVector(51,S*24,13),FVector(4,17,19),AccentColor,0,0,MobKey==TEXT("magma_cube"),0,Body);
        Piece(TEXT("CubeMouth"),FVector(51,0,-17),FVector(4,25,9),AccentColor,0,0,MobKey==TEXT("magma_cube"),0,Body);
        if(MobKey==TEXT("magma_cube"))for(int32 i=0;i<5;++i)Piece(TEXT("MagmaSeam"),FVector(0,0,-38+i*19),FVector(101,101,4),AccentColor,5,i,true,0,Body);
        if(MobKey==TEXT("sulfur_cube"))for(int32 i=0;i<6;++i){FAstraGeometry G;float A=i*PI/3;G.Spike(FVector(FMath::Cos(A)*32,FMath::Sin(A)*32,45),FVector(FMath::Cos(A)*39,FMath::Sin(A)*39,65),8,AccentColor);Geometry(TEXT("SulfurFacet"),FVector::ZeroVector,G,0,0,false,Body);}return;
    }
    const bool Squid=MobKey.Contains(TEXT("squid"));const bool Guardian=MobKey==TEXT("guardian");
    auto* Head=Piece(TEXT("FloatingHead"),FVector(0,0,107),FVector(Guardian?92:Squid?83:131,Guardian?90:Squid?83:131,Guardian?91:Squid?123:120),BaseColor,7,0,false,Squid?1:0);
    if(Guardian){
        Piece(TEXT("GuardianEyeWhite"),FVector(49,0,8),FVector(10,40,39),FLinearColor(.71f,.72f,.55f),0,0,false,0,Head);Piece(TEXT("GuardianIris"),FVector(56,0,8),FVector(8,20,23),AccentColor,7,0,true,0,Head);
        for(int32 i=0;i<12;++i){float A=i*PI/6;FAstraGeometry G;G.Spike(FVector(0,FMath::Cos(A)*42,FMath::Sin(A)*43),FVector(-9,FMath::Cos(A)*75,FMath::Sin(A)*74),7,AccentColor);Geometry(TEXT("GuardianSpine"),FVector::ZeroVector,G,5,A,false,Head);}
        FAstraGeometry Tail;Tail.Loft({FVector(-44,0,0),FVector(-83,0,1),FVector(-117,0,-6)},{FVector2D(18,20),FVector2D(10,12),FVector2D(3,4)},BaseColor);auto* T=Geometry(TEXT("GuardianTail"),FVector::ZeroVector,Tail,4,0,false,Head);Piece(TEXT("GuardianFin"),FVector(-118,0,-6),FVector(13,8,48),AccentColor,0,0,false,0,T);return;
    }
    for(int32 S:{-1,1}){
        Piece(TEXT("FloatingEye"),FVector(Squid?40:67,S*25,12),FVector(5,17,23),Squid?FLinearColor(.73f,.80f,.74f):FLinearColor(.12f,.12f,.14f),0,0,false,0,Head);
        if(!Squid){for(int32 i=0;i<3;++i)Piece(TEXT("GhastTear"),FVector(67,S*25,-7-i*11),FVector(4,7-i,10),Shade(AccentColor,1.f-i*.12f),0,0,false,0,Head);}else Piece(TEXT("SquidPupil"),FVector(44,S*25,12),FVector(3,8,13),FLinearColor(.012f,.023f,.035f),0,0,MobKey==TEXT("glow_squid"),0,Head);
    }
    Piece(TEXT("FloatingMouth"),FVector(Squid?42:67,0,-23),FVector(5,Squid?17:27,19),FLinearColor(.025f,.019f,.026f),11,0,false,0,Head);
    const int32 Count=Squid?8:9;
    for(int32 i=0;i<Count;++i){float A=i*2*PI/Count;FVector P=Squid?FVector(FMath::Cos(A)*30,FMath::Sin(A)*30,62):FVector((i/3-1)*38,(i%3-1)*38,61);FAstraGeometry G;float Len=Squid?85:52+(i%3)*14;G.Loft({FVector(0,0,0),FVector(8,0,-Len*.35f),FVector(14,6,-Len*.75f),FVector(19,10,-Len)},{FVector2D(Squid?9:13,Squid?9:13),FVector2D(8,9),FVector2D(6,7),FVector2D(3,4)},Shade(BaseColor,.9f),8);auto* Tentacle=Geometry(TEXT("Tentacle"),P,G,12,A);
        if(Squid)for(int32 r=0;r<4;++r)Piece(TEXT("TentacleSucker"),FVector(11,0,-14-r*Len*.2f),FVector(5,8,6),AccentColor,5,r,MobKey==TEXT("glow_squid"),1,Tentacle);
    }
}


void AAstraMob::BuildSmallAnimal()
{
    const bool Bird=OneOf(MobKey,{TEXT("chicken"),TEXT("parrot")});const bool Fish=OneOf(MobKey,{TEXT("cod"),TEXT("salmon"),TEXT("pufferfish")});
    const bool Winged=Bird||bFlying;const bool Rabbit=MobKey==TEXT("rabbit");const bool Bug=MobKey==TEXT("silverfish")||MobKey==TEXT("endermite");
    const FLinearColor Dark(.012f,.012f,.008f),Ivory(.73f,.68f,.51f);
    if(Fish){
        Piece(TEXT("FishBody"),FVector(0,0,38),FVector(97,MobKey==TEXT("pufferfish")?62:35,MobKey==TEXT("pufferfish")?62:42),BaseColor,4,0,false,1);
        auto* Head=Piece(TEXT("FishHead"),FVector(39,0,39),FVector(36,33,38),AccentColor,7,0,false,1);
        for(int32 S:{-1,1}){Piece(TEXT("FishEye"),FVector(12,S*16,7),FVector(9,5,9),Ivory,0,0,false,1,Head);Piece(TEXT("FishPupil"),FVector(14,S*19,7),FVector(5,3,6),Dark,0,0,false,0,Head);}
        FAstraGeometry Tail;Tail.Face({FVector(0,0,0),FVector(-34,0,25),FVector(-27,0,0),FVector(-34,0,-25)},AccentColor);Tail.Face({FVector(-34,0,-25),FVector(-27,0,0),FVector(-34,0,25),FVector(0,0,0)},AccentColor);Geometry(TEXT("FishTail"),FVector(-44,0,38),Tail,4);
        FAstraGeometry Dorsal;Dorsal.Spike(FVector(-4,0,53),FVector(-12,0,85),13,AccentColor,4);Geometry(TEXT("DorsalFin"),FVector::ZeroVector,Dorsal);
        for(int32 S:{-1,1}){FAstraGeometry Fin;Fin.Spike(FVector(14,S*15,35),FVector(-11,S*39,20),9,AccentColor,4);Geometry(TEXT("FishFin"),FVector::ZeroVector,Fin,3,S);}
        if(MobKey==TEXT("pufferfish"))for(int32 i=0;i<18;++i){float A=i*2.39996f;FVector P(FMath::Cos(A)*33,FMath::Sin(A)*29,FMath::Sin(i*.9f)*25);FAstraGeometry G;G.Spike(P,P*1.38f,3,AccentColor);Geometry(TEXT("PufferSpike"),FVector(0,0,38),G);}return;
    }
    if(Bug){
        for(int32 i=0;i<7;++i){float Size=38-i*3;Piece(TEXT("BugSegment"),FVector(23-i*16,0,18),FVector(21,Size,Size*.7f),Shade(BaseColor,1.f-i*.055f),4,i*.7f,false,1);for(int32 S:{-1,1}){FAstraGeometry G;G.Loft({FVector(0,0,0),FVector(0,S*25,-4),FVector(-6,S*32,-12)},{FVector2D(2,2),FVector2D(2,2),FVector2D(.7f,.7f)},AccentColor,5);Geometry(TEXT("BugLeg"),FVector(19-i*16,S*10,15),G,3,i+S);}}
        for(int32 S:{-1,1}){Piece(TEXT("BugEye"),FVector(33,S*8,21),FVector(4,5,4),AccentColor,5,S,MobKey==TEXT("endermite"));FAstraGeometry G;G.Loft({FVector(0,0,0),FVector(20,S*9,8),FVector(36,S*19,5)},{FVector2D(2,2),FVector2D(1.5f,1.5f),FVector2D(.4f,.4f)},BaseColor,5);Geometry(TEXT("Antenna"),FVector(31,S*7,21),G);}return;
    }
    const float H=Bird?39:Rabbit?34:MobKey==TEXT("allay")?48:35;
    Piece(TEXT("SmallBody"),FVector(-7,0,H),FVector(Bird?49:Rabbit?53:MobKey==TEXT("allay")?27:75,Bird?40:Rabbit?39:MobKey==TEXT("allay")?29:55,Bird?53:Rabbit?38:MobKey==TEXT("allay")?49:37),BaseColor,0,0,false,1);
    auto* Head=Piece(TEXT("SmallHead"),FVector(Bird?22:34,0,H+(Bird?34:Rabbit?21:10)),FVector(Bird?31:Rabbit?35:39,Bird?30:Rabbit?32:45,Bird?35:Rabbit?34:29),BaseColor,7);
    for(int32 S:{-1,1}){
        Piece(TEXT("SmallEyeSocket"),FVector(13,S*(Bird?15:22),8),FVector(11,5,13),MobKey==TEXT("bee")?Dark:AccentColor,0,0,false,0,Head);
        Piece(TEXT("SmallEye"),FVector(17,S*(Bird?17:24),9),FVector(6,3,8),MobKey==TEXT("allay")?FLinearColor(.7f,1.f,1.f):Dark,0,0,MobKey==TEXT("allay")||MobKey==TEXT("phantom"),0,Head);
        Piece(TEXT("EyeGlint"),FVector(18,S*(Bird?19:26),11),FVector(2,2,3),Ivory,0,0,false,0,Head);
    }
    if(Bird){
        FAstraGeometry Beak;Beak.Loft({FVector(15,0,-3),FVector(31,0,-4),FVector(40,0,-6)},{FVector2D(9,10),FVector2D(6,6),FVector2D(1,1)},FLinearColor(.76f,.41f,.07f),4);Geometry(TEXT("Beak"),FVector::ZeroVector,Beak,0,0,false,Head);
        if(MobKey==TEXT("chicken")){Piece(TEXT("Comb"),FVector(-3,0,23),FVector(22,9,14),AccentColor,0,0,false,0,Head);Piece(TEXT("Wattle"),FVector(17,0,-22),FVector(9,12,16),AccentColor,0,0,false,0,Head);}
    }
    if(Rabbit){for(int32 S:{-1,1}){auto* Ear=Piece(TEXT("RabbitEar"),FVector(-4,S*13,37),FVector(17,11,48),BaseColor,12,S,false,0,Head);Piece(TEXT("EarPink"),FVector(9,0,2),FVector(2,6,34),FLinearColor(.57f,.28f,.27f),0,0,false,0,Ear);}Piece(TEXT("RabbitTail"),FVector(-38,0,39),FVector(26,26,25),Ivory,4,0,false,1);}
    if(MobKey==TEXT("frog")){for(int32 S:{-1,1}){Piece(TEXT("FrogEyeBulge"),FVector(29,S*25,61),FVector(20,21,20),BaseColor,0,0,false,1);Piece(TEXT("FrogEyeGold"),FVector(37,S*28,64),FVector(10,9,9),AccentColor);}}
    if(MobKey==TEXT("turtle")){
        Piece(TEXT("TurtleShell"),FVector(-15,0,45),FVector(85,69,47),Shade(BaseColor,.54f),0,0,false,1);
        for(int32 i=-1;i<=1;++i)for(int32 S:{-1,1})Piece(TEXT("ShellScute"),FVector(-15+i*22,S*17,64),FVector(24,29,8),Shade(BaseColor,.85f+(i+1)*.06f));
    }
    if(MobKey==TEXT("axolotl")){
        for(int32 S:{-1,1})for(int32 i=0;i<3;++i){FAstraGeometry G;G.Loft({FVector(0,0,0),FVector((i-1)*15,S*18,10),FVector((i-1)*25,S*25,15)},{FVector2D(3,3),FVector2D(3,3),FVector2D(.8f,.8f)},AccentColor,5);Geometry(TEXT("ExternalGill"),FVector(-5,S*22,0),G,12,i+S,false,Head);}
        FAstraGeometry Tail;Tail.Loft({FVector(-38,0,35),FVector(-68,0,36),FVector(-97,0,41)},{FVector2D(12,12),FVector2D(6,14),FVector2D(1,4)},BaseColor);Geometry(TEXT("AxolotlTail"),FVector::ZeroVector,Tail,4);
    }
    if(MobKey==TEXT("bee")){
        for(int32 i=0;i<3;++i)Piece(TEXT("BeeStripe"),FVector(-30+i*21,0,H),FVector(9,56,39),AccentColor);
        for(int32 S:{-1,1}){FAstraGeometry G;G.Loft({FVector(2,S*12,14),FVector(8,S*21,31),FVector(19,S*26,32)},{FVector2D(2,2),FVector2D(2,2),FVector2D(1,1)},AccentColor,5);Geometry(TEXT("BeeAntenna"),FVector::ZeroVector,G,12,S,false,Head);}
        FAstraGeometry Sting;Sting.Spike(FVector(-43,0,H),FVector(-62,0,H-3),5,AccentColor);Geometry(TEXT("BeeSting"),FVector::ZeroVector,Sting);
    }
    if(Winged){
        for(int32 S:{-1,1}){
            const bool Membrane=OneOf(MobKey,{TEXT("bat"),TEXT("phantom")});const float Reach=MobKey==TEXT("phantom")?139:Membrane?98:Bird?53:72;
            FAstraGeometry G;if(Membrane){TArray<FVector> P={FVector(0,0,0),FVector(30,S*Reach*.57f,18),FVector(4,S*Reach,3),FVector(-19,S*Reach*.70f,-5),FVector(-40,S*Reach*.76f,-14),FVector(-27,S*Reach*.35f,-8),FVector(-37,0,-9)};G.Face(P,AccentColor);Algo::Reverse(P);G.Face(P,AccentColor);G.Loft({FVector(0,0,0),FVector(30,S*Reach*.57f,18),FVector(4,S*Reach,3)},{FVector2D(4,4),FVector2D(3,3),FVector2D(.7f,.7f)},BaseColor,5);}else{G.Ellipsoid(FVector(-13,S*Reach*.42f,0),FVector(Bird?45:35,Reach,5),MobKey==TEXT("bee")?FLinearColor(.63f,.72f,.73f):AccentColor,10,5);if(Bird)for(int32 i=0;i<5;++i)G.Box(FVector(-24-i*4,S*(20+i*7),-3),FVector(28,8,5),Shade(AccentColor,.7f+i*.07f),1);}
            Geometry(TEXT("SmallWing"),FVector(0,S*18,H+14),G,15,S);
        }
    }
    if(!bFlying||Bird)for(int32 S:{-1,1}){
        const int32 Pairs=Bird?1:2;for(int32 i=0;i<Pairs;++i){auto* Leg=Piece(TEXT("Leg"),FVector((i==0?-19:23),S*(Bird?11:24),Bird?18:15),FVector(Bird?6:Rabbit?15:19,Bird?6:14,Bird?24:20),Bird?AccentColor:BaseColor,1,S*(i==0?1:-1)>0?0:PI);Piece(TEXT("SmallFoot"),FVector(10,0,-10),FVector(Bird?25:Rabbit?31:24,Bird?18:17,6),AccentColor,0,0,false,0,Leg);}
    }
}

void AAstraMob::Tick(float DeltaSeconds)
{
    Super::Tick(DeltaSeconds);if(!VoxelWorld)return;const float DT=FMath::Min(DeltaSeconds,.08f);Age+=DT;
    if(bDead){DeathClock+=DT;if(Family==Dragon){SetActorLocation(GetActorLocation()+FVector(0,0,DT*90));if(FMath::Fmod(DeathClock,.2f)<DT)VoxelWorld->Effect(GetActorLocation()+Random.VRand()*320,FLinearColor(.64f,.12f,1.f),16,400);SetActorRotation(GetActorRotation()+FRotator(0,DT*6,DT*8));if(DeathClock>6.f)Destroy();}else{SetActorRotation(GetActorRotation()+FRotator(0,0,DT*160));SetActorScale3D(FVector(FMath::Max(.03f,1-DeathClock*1.8f)*(bBaby?.55f:1)));if(DeathClock>.6f)Destroy();}return;}
    HurtClock=FMath::Max(0.f,HurtClock-DT);AttackClock-=DT;SpecialClock-=DT;Provoked=FMath::Max(0.f,Provoked-DT);LoveClock=FMath::Max(0.f,LoveClock-DT);
    if(!Player.IsValid())Player=Cast<AAstraCharacter>(UGameplayStatics::GetPlayerCharacter(this,0));
    DecisionClock-=DT;if(DecisionClock<=0){DecisionClock=.23f;Think(.23f);}
    if(MobKey==TEXT("creeper")){
        const bool Close=Player.IsValid()&&!Player->bCreative&&FVector::Dist(GetActorLocation(),Player->GetActorLocation())<285;
        if(Close){if(Fuse<=0)VoxelWorld->Sound(TEXT("fuse"),GetActorLocation(),.6f);Fuse+=DT;MoveDirection=FVector::ZeroVector;if(Fuse>1.55f){bDead=true;Collider->SetCollisionEnabled(ECollisionEnabled::NoCollision);VoxelWorld->Explode(GetActorLocation()+FVector(0,0,55),3.1f,20);Destroy();return;}}
        else Fuse=FMath::Max(0.f,Fuse-DT*2);
    }
    Move(DT);Animate(DT);
    if(GetActorLocation().Z<-13000)Destroy();
    if(Player.IsValid()&&!bBoss&&!bStationary&&Age>240&&FVector::DistSquared(GetActorLocation(),Player->GetActorLocation())>FMath::Square(22000.f))Destroy();
}

void AAstraMob::Think(float DT)
{
    if(!Player.IsValid())return;
    AAstraCharacter* P=Player.Get();const FVector Position=GetActorLocation(),To=P->GetActorLocation()-Position;const float Distance=To.Size();const bool Survival=!P->bCreative&&P->Health>0;
    const bool Day=VoxelWorld->Dimension==0&&VoxelWorld->TimeOfDay>.20f&&VoxelWorld->TimeOfDay<.72f;
    bool Aggressive=Survival&&(bHostile||Provoked>0)&&(Damage>0||MobKey==TEXT("creeper"));
    if(MobKey==TEXT("enderman")&&Survival&&Distance<2000){FVector Eye=Position+FVector(0,0,260);FVector Look=(Eye-P->GetPawnViewLocation()).GetSafeNormal();if(FVector::DotProduct(Look,P->GetBaseAimRotation().Vector())>.995f)Provoked=25;Aggressive=Provoked>0;}
    if(MobKey==TEXT("spider")&&Day&&Provoked<=0)Aggressive=false;
    if(MobKey==TEXT("creaking")&&Aggressive){FVector Toward=(Position-P->GetPawnViewLocation()).GetSafeNormal();if(FVector::DotProduct(Toward,P->GetBaseAimRotation().Vector())>.55f){MoveDirection=FVector::ZeroVector;return;}}
    if(LoveClock>0&&SpecialClock<=0){VoxelWorld->Effect(Position+FVector(0,0,BodyHeight),FLinearColor(.91f,.10f,.20f),3,35);SpecialClock=1;for(AAstraMob* Other:VoxelWorld->Mobs){if(Other&&Other!=this&&!Other->bDead&&Other->MobKey==MobKey&&Other->LoveClock>0&&!Other->bBaby&&FVector::DistSquared(Other->GetActorLocation(),Position)<90000){LoveClock=Other->LoveClock=0;AAstraMob* Baby=VoxelWorld->SpawnMob(MobKey,Position+FVector(75,0,0));if(Baby){Baby->bBaby=true;Baby->SetActorScale3D(FVector(.55f));Baby->Health=Baby->MaxHealth*.5f;}P->XP+=3;P->Notify(TEXT("A baby animal was born"));break;}}}
    if(Family==Dragon){
        const float Phase=FMath::Fmod(Age,46.f),Orbit=Age*.18f;
        FVector Goal=Home+FVector(FMath::Cos(Orbit)*2300,FMath::Sin(Orbit)*2300,FMath::Sin(Age*.3f)*260);
        if(Phase>28&&Phase<38)Goal=Home+FVector(0,0,-1470);
        else if(Phase>23&&Phase<=28&&Survival)Goal=P->GetActorLocation()+FVector(0,0,410);
        MoveDirection=(Goal-Position).GetSafeNormal();Speed=Phase>28&&Phase<38?FMath::Clamp((Goal-Position).Size()*1.1f,60.f,680.f):950.f;
        if(SpecialClock<=0){SpecialClock=1.f;for(AAstraMob* Crystal:VoxelWorld->Mobs){if(Crystal&&Crystal->MobKey==TEXT("end_crystal")&&!Crystal->bDead&&FVector::DistSquared(Crystal->GetActorLocation(),Position)<FMath::Square(6500.f)){Health=FMath::Min(MaxHealth,Health+2);FVector Start=Crystal->GetActorLocation()+FVector(0,0,100);FVector End=Position+FVector(0,0,220);for(int32 i=0;i<12;++i)VoxelWorld->Effect(FMath::Lerp(Start,End,i/11.f),FLinearColor(.63f,.18f,.85f),1,10);break;}}}
        if(Aggressive&&AttackClock<=0){AttackClock=Phase>28&&Phase<38?.8f:3;Shoot(P->GetActorLocation(),FLinearColor(.63f,.065f,.78f),800,2.1f,8);if(Distance<570)P->DamagePlayer(12);}
        return;
    }
    if(Family==Wither){
        FVector Goal=Aggressive?P->GetActorLocation()+FVector(FMath::Cos(Age*.35f)*650,FMath::Sin(Age*.35f)*650,750):Home+FVector(FMath::Cos(Age*.4f)*450,FMath::Sin(Age*.4f)*450,400);
        MoveDirection=(Goal-Position).GetSafeNormal();if(Aggressive&&Age>4&&AttackClock<=0){AttackClock=Health<MaxHealth*.5f?1.0f:2.f;Shoot(P->GetActorLocation()+FVector(0,0,40),FLinearColor(.11f,.31f,.34f),740,1.7f,8);}
        if(SpecialClock<=0){SpecialClock=1;Health=FMath::Min(MaxHealth,Health+1);VoxelWorld->Effect(Position+FVector(0,0,170),FLinearColor(.07f,.12f,.14f),4,50);}return;
    }
    if(bStationary){MoveDirection=FVector::ZeroVector;if(MobKey==TEXT("shulker")&&Aggressive&&Distance<2200&&AttackClock<=0){AttackClock=3.8f;Shoot(P->GetActorLocation(),FLinearColor(.75f,.49f,.77f),380,0,4);}return;}
    if(MobKey==TEXT("enderman")&&SpecialClock<=0){SpecialClock=Random.FRandRange(4,9);const int32 Feet=VoxelWorld->GetBlock(Astra::Cell(Position));if(Aggressive||Astra::Def(Feet).bFluid)TeleportNear(Aggressive?P->GetActorLocation():Home);}
    if((MobKey==TEXT("iron_golem")||bTamed)&&SpecialClock<=0){SpecialClock=1.f;for(AAstraMob* Other:VoxelWorld->Mobs){if(Other&&Other!=this&&!Other->bDead&&Other->bHostile&&FVector::DistSquared(Other->GetActorLocation(),Position)<160000){Other->Hit(MobKey==TEXT("iron_golem")?12:4,(Other->GetActorLocation()-Position).GetSafeNormal()+FVector(0,0,1));VoxelWorld->Sound(TEXT("hit"),Position,.6f);break;}}}
    if(Day&&OneOf(MobKey,{TEXT("zombie"),TEXT("skeleton"),TEXT("drowned"),TEXT("stray")})&&SpecialClock<=0){SpecialClock=2;FIntVector Cell=Astra::Cell(Position);if(Cell.Z>=VoxelWorld->Height(Cell.X,Cell.Y)){Hit(1,FVector::ZeroVector);VoxelWorld->Effect(Position+FVector(0,0,90),FLinearColor(1,.28f,.03f),5,40);}}
    if(Aggressive&&Distance<3300){
        MoveDirection=To.GetSafeNormal2D();
        const bool Ranged=OneOf(MobKey,{TEXT("skeleton"),TEXT("stray"),TEXT("bogged"),TEXT("pillager"),TEXT("witch"),TEXT("blaze"),TEXT("ghast"),TEXT("evoker"),TEXT("guardian"),TEXT("warden")});
        if(Ranged&&Distance<1700){if(Distance<600)MoveDirection=-To.GetSafeNormal2D();else MoveDirection=FVector::ZeroVector;
            if(AttackClock<=0){AttackClock=MobKey==TEXT("ghast")?3.5f:MobKey==TEXT("blaze")?1.5f:2.2f;Shoot(P->GetActorLocation()+FVector(0,0,20),MobKey==TEXT("witch")?FLinearColor(.41f,.75f,.12f):MobKey==TEXT("warden")?FLinearColor(.07f,.8f,.8f):MobKey==TEXT("ghast")||MobKey==TEXT("blaze")?FLinearColor(1,.27f,.025f):FLinearColor(.63f,.57f,.4f),MobKey==TEXT("ghast")?550:850,MobKey==TEXT("ghast")?2.3f:0,Damage);}
        }
        if(!Ranged&&MobKey!=TEXT("creeper")&&Distance<170*ModelScale&&AttackClock<=0){AttackClock=1.15f;P->DamagePlayer(Damage);VoxelWorld->Sound(TEXT("hit"),Position,.65f);}
    }else if(bTamed&&Distance>260&&Distance<4000){MoveDirection=To.GetSafeNormal2D();}
    else if(Provoked>0&&!bHostile&&Damage<=0&&Distance<1300){MoveDirection=-To.GetSafeNormal2D();}
    else if(Random.FRand()<.12f){float A=Random.FRand()*2*PI;MoveDirection=Random.FRand()<.25f?FVector::ZeroVector:FVector(FMath::Cos(A),FMath::Sin(A),0);if(FVector::DistSquared(Position,Home)>FMath::Square(1800.f))MoveDirection=(Home-Position).GetSafeNormal2D();}
    if(!bHostile&&Family==Quadruped&&Distance>180&&Distance<950){const FString Held=Astra::Def(P->Selected().Id).Key;const bool Lured=(OneOf(MobKey,{TEXT("cow"),TEXT("sheep"),TEXT("goat"),TEXT("mooshroom")})&&Held==TEXT("wheat"))||(MobKey==TEXT("pig")&&OneOf(Held,{TEXT("carrot"),TEXT("potato")}));if(Lured)MoveDirection=To.GetSafeNormal2D();}
    if(bFlying){MoveDirection.Z=(Home.Z+(MobKey==TEXT("ghast")?450:190)+FMath::Sin(Age*.8f)*100-Position.Z)*.006f;MoveDirection=MoveDirection.GetClampedToMaxSize(1);}
    if(bAquatic){FIntVector Cell=Astra::Cell(Position);if(Astra::Def(VoxelWorld->GetBlock(Cell)).bFluid){MoveDirection.Z=FMath::Sin(Age*.55f)*.25f;}}
    if(MobKey==TEXT("slime")||MobKey==TEXT("magma_cube")||MobKey==TEXT("sulfur_cube")||MobKey==TEXT("rabbit")||MobKey==TEXT("frog"))if(bGrounded&&SpecialClock<=0){VerticalSpeed=MobKey==TEXT("rabbit")?290:340;SpecialClock=Random.FRandRange(1,2.5f);bGrounded=false;}
}

void AAstraMob::Move(float DT)
{
    FVector Position=GetActorLocation();
    if(bStationary)return;
    const bool Swim=bAquatic&&Astra::Def(VoxelWorld->GetBlock(Astra::Cell(Position+FVector(0,0,30)))).bFluid;
    FVector Step=MoveDirection*Speed*DT+Impulse*DT;Impulse*=FMath::Exp(-DT*5);
    if(bFlying||Swim){Position+=Step;if(Swim)Position.Z+=FMath::Sin(Age*1.3f)*DT*11;}
    else{
        Step.Z=0;FVector Candidate=Position+Step;const FIntVector Foot=Astra::Cell(Candidate+FVector(0,0,25));const FAstraItemDef& Block=Astra::Def(VoxelWorld->GetBlock(Foot));
        if(Block.bSolid&&!Block.bFluid&&Block.Id!=0){const FAstraItemDef& Above=Astra::Def(VoxelWorld->GetBlock(Foot+FIntVector(0,0,1)));if(!Above.bSolid||Above.Id==0){Candidate.Z=(Foot.Z+1)*Astra::BlockSize+.5f;VerticalSpeed=0;}
            else{Candidate=Position;MoveDirection=FVector(-MoveDirection.Y,MoveDirection.X,0);}}
        Position.X=Candidate.X;Position.Y=Candidate.Y;Position.Z=Candidate.Z;VerticalSpeed=FMath::Max(-1800.f,VerticalSpeed-980.f*DT);float Next=Position.Z+VerticalSpeed*DT;
        FIntVector Under=Astra::Cell(FVector(Position.X,Position.Y,Next-1));const FAstraItemDef& Ground=Astra::Def(VoxelWorld->GetBlock(Under));
        bool Landed=false;if(VerticalSpeed<=0){const int32 Top=Astra::Cell(Position-FVector(0,0,1)).Z;for(int32 Z=Top;Z>=Under.Z;--Z){const FAstraItemDef& Test=Astra::Def(VoxelWorld->GetBlock(FIntVector(Under.X,Under.Y,Z)));if(Test.Id!=0&&Test.bSolid&&!Test.bFluid){Position.Z=(Z+1)*Astra::BlockSize+.5f;VerticalSpeed=0;bGrounded=true;Landed=true;break;}}}if(!Landed){Position.Z=Next;bGrounded=false;}
        const FAstraItemDef& Fluid=Astra::Def(VoxelWorld->GetBlock(Astra::Cell(Position+FVector(0,0,30))));if(Fluid.bFluid){VerticalSpeed=FMath::Max(VerticalSpeed,-75.f);if(MobKey==TEXT("strider")&&Fluid.Key==TEXT("lava")){Position.Z=(Astra::Cell(Position).Z+1)*100.f;VerticalSpeed=0;bGrounded=true;}}
    }
    SetActorLocation(Position);
    FVector Facing=MoveDirection;if(Player.IsValid()&&!Player->bCreative&&(bHostile||Provoked>0)&&FVector::DistSquared(Position,Player->GetActorLocation())<FMath::Square(1700.f)&&Family!=Dragon)Facing=Player->GetActorLocation()-Position;
    if(Facing.SizeSquared2D()>.01f){FRotator Target=Facing.Rotation();Target.Pitch=Family==Dragon?FMath::Clamp(Target.Pitch*.5f,-24.f,24.f):0;Target.Roll=0;SetActorRotation(FMath::RInterpTo(GetActorRotation(),Target,DT,Family==Dragon?1.7f:5.f));}
}

void AAstraMob::Animate(float DT)
{
    if(Player.IsValid()&&FVector::DistSquared(GetActorLocation(),Player->GetActorLocation())>FMath::Square(14000.f))return;
    float Moving=MoveDirection.SizeSquared2D()>.02f?1.f:0;WalkClock+=DT*(Speed*.037f+1);const float Sine=FMath::Sin(WalkClock);
    for(FPart& P:Parts){if(!P.Mesh)continue;FVector Location=P.Base;FRotator Rotation=P.Rotation;FVector Scale=P.Mesh->GetAttachParent()==RootComponent?FVector(ModelScale):FVector::OneVector;if(Family==Dragon||Family==Wither)Scale=FVector::OneVector;
        switch(P.Motion){
            case 1:Rotation.Pitch+=FMath::Sin(WalkClock+P.Phase)*Moving*(Family==Dragon?13:28);break;
            case 2:Rotation.Pitch-=FMath::Sin(WalkClock+P.Phase)*Moving*24;if(bHostile&&AttackClock>.8f)Rotation.Pitch-=35;break;
            case 3:Rotation.Yaw+=FMath::Sin(WalkClock+P.Phase)*Moving*17;Rotation.Roll+=FMath::Cos(WalkClock+P.Phase)*Moving*9;break;
            case 4:Rotation.Yaw+=FMath::Sin(Age*3+P.Phase)*18;break;
            case 5:Scale*=1+FMath::Sin(Age*3+P.Phase)*.045f;break;
            case 6:{float Row=FMath::Floor(P.Phase/10);float A=Age*(1.6f-Row*.25f)+P.Phase;Location.X=FMath::Cos(A)*(46+Row*8)*ModelScale;Location.Y=FMath::Sin(A)*(46+Row*8)*ModelScale;Location.Z+=(FMath::Sin(Age*3+P.Phase)*7)*ModelScale;Rotation.Pitch+=FMath::Sin(A)*16;break;}
            case 7:Rotation.Yaw+=FMath::Sin(Age*.8f+P.Phase)*7;Rotation.Pitch+=FMath::Sin(Age*1.3f)*3;break;
            case 8:Rotation.Roll+=P.Phase*(FMath::Sin(Age*2.9f)*27+8);Rotation.Yaw+=P.Phase*FMath::Cos(Age*2.9f)*5;break;
            case 9:Rotation.Yaw+=FMath::Sin(Age*1.4f-P.Phase)*8;Rotation.Pitch+=FMath::Cos(Age*1.1f-P.Phase)*4;break;
            case 10:Rotation.Pitch+=FMath::Sin(Age*1.8f-P.Phase)*4;Rotation.Yaw+=FMath::Sin(Age*.9f-P.Phase)*3;break;
            case 11:Rotation.Pitch+=12+FMath::Max(0.f,FMath::Sin(Age*1.7f))*17;break;
            case 12:Rotation.Pitch+=FMath::Sin(Age*2.2f+P.Phase)*14;Rotation.Roll+=FMath::Cos(Age*1.4f+P.Phase)*9;break;
            case 13:Location.Z+=FMath::Max(0.f,FMath::Sin(Age*.8f))*34*ModelScale;Rotation.Yaw+=FMath::Sin(Age*.8f)*8;break;
            case 14:Rotation.Yaw+=Age*(P.Phase==0?37:P.Phase*29);Rotation.Roll+=Age*13;Location.Z+=FMath::Sin(Age*1.7f)*8;break;
            case 15:Rotation.Roll+=P.Phase*FMath::Sin(Age*(MobKey==TEXT("bee")?41:12))*(bFlying?48:8);break;
            case 16:{const float Squash=bGrounded?1+FMath::Sin(Age*5)*.035f:.82f;Scale.Z*=Squash;Scale.X/=FMath::Sqrt(Squash);Scale.Y/=FMath::Sqrt(Squash);break;}
        }
        if(Fuse>0&&P.Mesh->GetAttachParent()==RootComponent)Scale*=1+Fuse*.07f+FMath::Sin(Age*45)*Fuse*.025f;
        if(HurtClock>0&&P.Mesh->GetAttachParent()==RootComponent)Location.X+=FMath::Sin(HurtClock*80)*3;
        P.Mesh->SetRelativeLocation(Location);P.Mesh->SetRelativeRotation(Rotation);P.Mesh->SetRelativeScale3D(Scale);
    }
}

void AAstraMob::Shoot(FVector Target,FLinearColor Color,float ProjectileSpeed,float ExplosionRadius,float ProjectileDamage)
{
    if(!VoxelWorld)return;FVector Start=GetActorLocation()+GetActorForwardVector()*(Family==Dragon?640:55)+FVector(0,0,Family==Dragon?430:BodyHeight*.72f);
    FActorSpawnParameters Params;Params.SpawnCollisionHandlingOverride=ESpawnActorCollisionHandlingMethod::AlwaysSpawn;
    AAstraProjectile* Projectile=GetWorld()->SpawnActor<AAstraProjectile>(AAstraProjectile::StaticClass(),Start,FRotator::ZeroRotator,Params);
    if(Projectile)Projectile->Init(VoxelWorld,this,(Target-Start).GetSafeNormal()*ProjectileSpeed,Color,ExplosionRadius,ProjectileDamage);
    VoxelWorld->Sound(TEXT("bow"),Start,.6f);
}

void AAstraMob::Hit(float Amount,FVector Direction)
{
    if(bDead||!VoxelWorld||Amount<=0||HurtClock>.12f)return;
    if(MobKey==TEXT("shulker")&&FMath::Sin(Age*.8f)<0)Amount*=.5f;
    if(Family==Wither&&Age<4)return;
    Health-=Amount;HurtClock=.22f;Provoked=25;
    if(!bStationary&&!bBoss){Impulse+=Direction.GetSafeNormal()*FMath::Clamp(Direction.Size(),180.f,500.f);VerticalSpeed=FMath::Max(VerticalSpeed,100.f);}
    VoxelWorld->Effect(GetActorLocation()+FVector(0,0,BodyHeight*.6f),FLinearColor(.80f,.08f,.045f),7,120);VoxelWorld->Sound(TEXT("mobhurt"),GetActorLocation(),.65f);
    if(Health<=0){Die();return;}
    if(MobKey==TEXT("enderman")&&Random.FRand()<.4f)TeleportNear(Player.IsValid()?Player->GetActorLocation():Home);
}

void AAstraMob::Die()
{
    if(bDead)return;bDead=true;Health=0;DeathClock=0;Collider->SetCollisionEnabled(ECollisionEnabled::NoCollision);
    const FVector Pos=GetActorLocation()+FVector(0,0,45);
    if(!Player.IsValid())Player=Cast<AAstraCharacter>(UGameplayStatics::GetPlayerCharacter(this,0));
    if(Player.IsValid()){Player->XP+=Experience;if(bBoss)Player->Notify(MobKey==TEXT("ender_dragon")?(VoxelWorld->Dimension==2?TEXT("The Ender Dragon has fallen! The return portal is open."):TEXT("Ender Dragon defeated!")):TEXT("Wither defeated! A Nether Star dropped below the boss."));}
    struct FLoot{const TCHAR* Mob;const TCHAR* Item;int32 Min,Max;};
    static const FLoot Loot[]={
        {TEXT("pig"),TEXT("raw_porkchop"),1,3},{TEXT("hoglin"),TEXT("raw_porkchop"),2,4},{TEXT("cow"),TEXT("raw_beef"),1,3},{TEXT("cow"),TEXT("leather"),1,2},{TEXT("mooshroom"),TEXT("raw_beef"),1,3},{TEXT("mooshroom"),TEXT("leather"),1,2},
        {TEXT("sheep"),TEXT("raw_mutton"),1,2},{TEXT("sheep"),TEXT("white_wool"),1,1},{TEXT("chicken"),TEXT("raw_chicken"),1,1},{TEXT("chicken"),TEXT("feather"),1,2},{TEXT("zombie"),TEXT("rotten_flesh"),1,2},{TEXT("drowned"),TEXT("rotten_flesh"),1,2},{TEXT("husk"),TEXT("rotten_flesh"),1,2},
        {TEXT("skeleton"),TEXT("bone"),1,2},{TEXT("skeleton"),TEXT("arrow"),1,2},{TEXT("stray"),TEXT("bone"),1,2},{TEXT("bogged"),TEXT("bone"),1,2},{TEXT("creeper"),TEXT("gunpowder"),1,2},{TEXT("spider"),TEXT("string"),1,2},
        {TEXT("enderman"),TEXT("ender_pearl"),1,1},{TEXT("blaze"),TEXT("blaze_rod"),1,2},{TEXT("ghast"),TEXT("ghast_tear"),1,1},{TEXT("ghast"),TEXT("gunpowder"),1,2},{TEXT("wither_skeleton"),TEXT("wither_skeleton_skull"),1,1},{TEXT("wither_skeleton"),TEXT("bone"),1,2},
        {TEXT("shulker"),TEXT("shulker_shell"),1,2},{TEXT("wither"),TEXT("nether_star"),1,1},{TEXT("slime"),TEXT("slime_ball"),1,3},{TEXT("magma_cube"),TEXT("magma_cream"),1,2},{TEXT("sulfur_cube"),TEXT("sulfur"),1,3},
        {TEXT("iron_golem"),TEXT("iron_ingot"),3,5},{TEXT("copper_golem"),TEXT("copper_ingot"),2,4},{TEXT("piglin"),TEXT("gold_nugget"),1,3},{TEXT("zombified_piglin"),TEXT("gold_nugget"),1,3},{TEXT("witch"),TEXT("redstone"),1,3},
        {TEXT("horse"),TEXT("leather"),1,2},{TEXT("donkey"),TEXT("leather"),1,2},{TEXT("llama"),TEXT("leather"),1,2},{TEXT("rabbit"),TEXT("leather"),1,1},{TEXT("cod"),TEXT("cod"),1,1},{TEXT("salmon"),TEXT("salmon"),1,1},
        {TEXT("guardian"),TEXT("prismarine_shard"),1,2},{TEXT("snow_golem"),TEXT("snowball"),2,5},{TEXT("evoker"),TEXT("emerald"),1,3},{TEXT("vindicator"),TEXT("emerald"),1,2},{TEXT("pillager"),TEXT("arrow"),1,3}
    };
    if(!bBaby)for(const FLoot& L:Loot)if(MobKey==L.Mob&&!(bSheared&&FString(L.Item)==TEXT("white_wool"))){int32 Id=Astra::Find(L.Item);if(Id)VoxelWorld->Drop(Pos,FAstraStack(Id,Random.RandRange(L.Min,L.Max)));}
    if(MobKey==TEXT("ender_dragon")){if(VoxelWorld->Dimension==2)VoxelWorld->DragonDefeated();VoxelWorld->Sound(TEXT("explosion"),Pos,1.5f);}
    if(MobKey==TEXT("end_crystal"))VoxelWorld->Explode(Pos,4.5f,18);
    if(!bBaby&&OneOf(MobKey,{TEXT("slime"),TEXT("magma_cube"),TEXT("sulfur_cube")})&&AbsorbedBlock.IsEmpty())for(int32 i=0;i<2;++i){AAstraMob* Child=VoxelWorld->SpawnMob(MobKey,Pos+FVector(i==0?-65:65,0,25));if(Child){Child->bBaby=true;Child->SetActorScale3D(FVector(.52f));Child->Health=Child->MaxHealth=5;Child->VerticalSpeed=260;}}
    VoxelWorld->Effect(Pos,Family==Dragon?FLinearColor(.7f,.10f,1.f):FLinearColor(.72f,.76f,.70f),bBoss?48:18,bBoss?400:160);
}

void AAstraMob::TeleportNear(FVector Location)
{
    if(!VoxelWorld)return;VoxelWorld->Effect(GetActorLocation()+FVector(0,0,120),FLinearColor(.53f,.06f,.8f),20,180);VoxelWorld->Sound(TEXT("portal"),GetActorLocation(),.5f);
    FVector Next=Location+FVector(Random.FRandRange(-650,650),Random.FRandRange(-650,650),0);Next=VoxelWorld->SafeSpawn(Next);SetActorLocation(Next);VoxelWorld->Effect(Next+FVector(0,0,100),FLinearColor(.62f,.12f,.82f),20,140);
}

bool AAstraMob::Interact(AAstraCharacter* P,FString ItemKey)
{
    if(!P||bDead||!VoxelWorld)return false;
    if(MobKey==TEXT("sheep")&&ItemKey==TEXT("shears")&&!bSheared){bSheared=true;for(FPart& Part:Parts)if(Part.Name==TEXT("WoolCurls")||Part.Name==TEXT("Fleece"))Part.Mesh->SetVisibility(false);VoxelWorld->Drop(GetActorLocation()+FVector(0,0,70),FAstraStack(Astra::Find(TEXT("white_wool")),3));P->Notify(TEXT("Sheared sheep: 3 wool"));VoxelWorld->Sound(TEXT("break"),GetActorLocation());return true;}
    if((MobKey==TEXT("cow")||MobKey==TEXT("mooshroom"))&&ItemKey==TEXT("bucket")){P->ConsumeSelected();P->AddItem(FAstraStack(Astra::Find(TEXT("milk_bucket")),1));P->Notify(TEXT("Filled a bucket of milk"));return true;}
    if((MobKey==TEXT("wolf")&&ItemKey==TEXT("bone"))||(MobKey==TEXT("cat")&&(ItemKey==TEXT("cod")||ItemKey==TEXT("salmon")))){P->ConsumeSelected();bTamed=true;Provoked=0;Health=MaxHealth;P->Notify(TEXT("Tamed! Your companion will follow and defend you."));Piece(TEXT("CompanionCollar"),FVector(50*ModelScale,0,78*ModelScale),FVector(16,54,29),FLinearColor(.66f,.025f,.03f));VoxelWorld->Effect(GetActorLocation()+FVector(0,0,110),FLinearColor(.95f,.12f,.2f),10,80);return true;}
    if(MobKey==TEXT("piglin")&&ItemKey==TEXT("gold_ingot")){P->ConsumeSelected();Provoked=0;const TCHAR* Goods[]={TEXT("ender_pearl"),TEXT("quartz"),TEXT("string"),TEXT("obsidian")};const FString Item=Goods[Random.RandRange(0,3)];VoxelWorld->Drop(GetActorLocation()+GetActorForwardVector()*90,FAstraStack(Astra::Find(Item),Random.RandRange(2,5)));P->Notify(TEXT("Piglin accepted your gold and offered a trade"));return true;}
    if(MobKey==TEXT("villager")){if(ItemKey==TEXT("emerald")){P->ConsumeSelected();P->AddItem(FAstraStack(Astra::Find(TEXT("bread")),6));P->Notify(TEXT("Farmer trade: 1 emerald for 6 bread"));}else if(ItemKey==TEXT("wheat")&&P->CountItem(Astra::Find(TEXT("wheat")))>=20){P->ConsumeItem(Astra::Find(TEXT("wheat")),20);P->AddItem(FAstraStack(Astra::Find(TEXT("emerald")),1));P->Notify(TEXT("Farmer trade: 20 wheat for 1 emerald"));}else P->Notify(TEXT("Farmer offers: 20 wheat > 1 emerald; 1 emerald > 6 bread"));return true;}
    if(MobKey==TEXT("sulfur_cube")){
        if(ItemKey==TEXT("shears")&&!AbsorbedBlock.IsEmpty()){P->AddItem(FAstraStack(Astra::Find(AbsorbedBlock)));AbsorbedBlock.Empty();bStationary=false;for(FPart& Part:Parts)if(Part.Name==TEXT("AbsorbedBlock"))Part.Mesh->SetVisibility(false);P->Notify(TEXT("The absorbed block was removed"));return true;}
        int32 Id=Astra::Find(ItemKey);if(Id&&Astra::Def(Id).bBlock&&AbsorbedBlock.IsEmpty()){P->ConsumeSelected();AbsorbedBlock=ItemKey;bStationary=true;Piece(TEXT("AbsorbedBlock"),FVector(0,0,113),FVector(42,42,42),Astra::Def(Id).Color);P->Notify(TEXT("Sulfur Cube absorbed the block; use shears to remove it"));return true;}
    }
    const bool Breed=(OneOf(MobKey,{TEXT("cow"),TEXT("sheep"),TEXT("goat"),TEXT("mooshroom")})&&ItemKey==TEXT("wheat"))||(MobKey==TEXT("pig")&&(ItemKey==TEXT("carrot")||ItemKey==TEXT("potato")))||(MobKey==TEXT("chicken")&&ItemKey==TEXT("wheat_seeds"))||(MobKey==TEXT("horse")&&ItemKey==TEXT("golden_carrot"))||(MobKey==TEXT("rabbit")&&ItemKey==TEXT("carrot"));
    if(Breed&&!bBaby){P->ConsumeSelected();LoveClock=30;Health=FMath::Min(MaxHealth,Health+3);P->Notify(TEXT("Animal is ready to breed. Feed another nearby animal."));VoxelWorld->Effect(GetActorLocation()+FVector(0,0,BodyHeight),FLinearColor(.91f,.10f,.20f),8,65);return true;}
    return false;
}

AAstraProjectile::AAstraProjectile()
{
    PrimaryActorTick.bCanEverTick=true;PrimaryActorTick.TickInterval=.016f;Mesh=CreateDefaultSubobject<UProceduralMeshComponent>(TEXT("ProjectileMesh"));RootComponent=Mesh;Mesh->SetCollisionEnabled(ECollisionEnabled::NoCollision);Mesh->SetCastShadow(false);
}
void AAstraProjectile::Init(AAstraWorld* InWorld,AAstraMob* InOwner,FVector InVelocity,FLinearColor InColor,float Radius,float InDamage)
{
    VoxelWorld=InWorld;Shooter=InOwner;Velocity=InVelocity;Color=InColor;Explosion=Radius;Damage=InDamage;
    FAstraGeometry G;if(Explosion>0||InOwner->MobKey==TEXT("blaze")||InOwner->MobKey==TEXT("witch")||InOwner->MobKey==TEXT("shulker")){G.Ellipsoid(FVector::ZeroVector,FVector(Explosion>0?46:23),Color,10,6);G.Ellipsoid(FVector(-16,0,0),FVector(53,22,22),Shade(Color,.7f),8,5);}else{G.Box(FVector::ZeroVector,FVector(58,3,3),FLinearColor(.34f,.22f,.075f),.5f);G.Spike(FVector(28,0,0),FVector(42,0,0),5,FLinearColor(.4f,.44f,.43f),4);for(int32 S:{-1,1})G.Box(FVector(-23,S*4,0),FVector(13,8,1.5f),FLinearColor(.8f,.77f,.66f),.2f);}
    UMaterialInterface* Material=LoadObject<UMaterialInterface>(nullptr,Explosion>0?TEXT("/Game/AstraMinecraft/Generated/Materials/M_EntityGlow.M_EntityGlow"):TEXT("/Game/AstraMinecraft/Generated/Materials/M_Entity.M_Entity"));G.Upload(Mesh,Material);SetActorRotation(Velocity.Rotation());
}
void AAstraProjectile::Tick(float DT)
{
    Super::Tick(DT);if(!VoxelWorld){Destroy();return;}Life-=DT;if(Life<=0){Destroy();return;}
    const FVector Old=GetActorLocation(),Next=Old+Velocity*FMath::Min(DT,.1f);bool HitSomething=false;FVector Impact=Next;
    AAstraCharacter* P=Cast<AAstraCharacter>(UGameplayStatics::GetPlayerCharacter(this,0));
    if(P&&!P->bCreative&&P->Health>0){const FVector Closest=FMath::ClosestPointOnSegment(P->GetActorLocation(),Old,Next);if(FVector::DistSquared(P->GetActorLocation(),Closest)<FMath::Square(65.f)){Impact=Closest;P->DamagePlayer(Damage);HitSomething=true;if(Shooter.IsValid()&&Shooter->MobKey==TEXT("witch"))P->DamagePlayer(2);}}
    FIntVector Cell,Adjacent;if(!HitSomething&&VoxelWorld->Trace(Old,(Next-Old).GetSafeNormal(),FVector::Dist(Old,Next),Cell,Adjacent)){HitSomething=true;Impact=Astra::Center(Cell);}
    if(HitSomething){if(Explosion>0)VoxelWorld->Explode(Impact,Explosion,Damage);else VoxelWorld->Effect(Impact,Color,10,90);Destroy();return;}
    SetActorLocation(Next);TrailClock-=DT;if(TrailClock<=0){TrailClock=.10f;VoxelWorld->Effect(Next,Color,2,18);}
    if(Shooter.IsValid()&&Shooter->MobKey==TEXT("shulker")&&P&&!P->bCreative)Velocity=FMath::Lerp(Velocity,(P->GetActorLocation()-Next).GetSafeNormal()*380.f,FMath::Clamp(DT*.8f,0.f,1.f));
    SetActorRotation(Velocity.Rotation());
}
