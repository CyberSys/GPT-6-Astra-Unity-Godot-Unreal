#pragma once
#include "CoreMinimal.h"
#include "ProceduralMeshComponent.h"

// Project-owned beveled and lofted geometry. All vertices are authored at runtime;
// no engine primitive meshes or third-party creature assets are used.
struct FAstraGeometry
{
    TArray<FVector> V,N;
    TArray<int32> T;
    TArray<FVector2D> UV;
    TArray<FLinearColor> C;
    TArray<FProcMeshTangent> Tangents;
    void Face(const TArray<FVector>& P, FLinearColor Color)
    {
        if(P.Num()<3) return;
        const int32 Start=V.Num();
        const FVector Normal=FVector::CrossProduct(P[1]-P[0],P[2]-P[0]).GetSafeNormal();
        const FVector U=(P[1]-P[0]).GetSafeNormal();
        const FVector W=FVector::CrossProduct(Normal,U);
        for(int32 i=0;i<P.Num();++i){V.Add(P[i]);N.Add(Normal);UV.Add(FVector2D(FVector::DotProduct(P[i]-P[0],U),FVector::DotProduct(P[i]-P[0],W))/80.f);C.Add(Color);Tangents.Add(FProcMeshTangent(U,false));}
        for(int32 i=1;i<P.Num()-1;++i){T.Add(Start);T.Add(Start+i);T.Add(Start+i+1);}
    }
    void Box(FVector Center,FVector Size,FLinearColor Color,float Bevel=3.f)
    {
        const FVector H=Size*.5f;
        const float B=FMath::Clamp(Bevel,0.1f,FMath::Min3(H.X,H.Y,H.Z)*.65f);
        const FVector2D Points[8]={{-H.X+B,-H.Y},{H.X-B,-H.Y},{H.X,-H.Y+B},{H.X,H.Y-B},{H.X-B,H.Y},{-H.X+B,H.Y},{-H.X,H.Y-B},{-H.X,-H.Y+B}};
        FVector Rings[4][8];
        for(int32 r=0;r<4;++r){float Z=r==0?-H.Z:r==1?-H.Z+B:r==2?H.Z-B:H.Z;for(int32 i=0;i<8;++i){FVector2D Q=Points[i];if(r==0||r==3){Q.X*=FMath::Max(.2f,(H.X-B)/H.X);Q.Y*=FMath::Max(.2f,(H.Y-B)/H.Y);}Rings[r][i]=Center+FVector(Q.X,Q.Y,Z);}}
        for(int32 r=0;r<3;++r)for(int32 i=0;i<8;++i){int32 j=(i+1)%8;Face({Rings[r][i],Rings[r][j],Rings[r+1][j],Rings[r+1][i]},Color);}
        TArray<FVector> Bottom,Top;for(int32 i=0;i<8;++i){Bottom.Add(Rings[0][7-i]);Top.Add(Rings[3][i]);}Face(Bottom,Color);Face(Top,Color);
    }
    void Ellipsoid(FVector Center,FVector Size,FLinearColor Color,int32 Segments=12,int32 Rows=8)
    {
        for(int32 r=0;r<Rows;++r)for(int32 s=0;s<Segments;++s){TArray<FVector> P;for(int32 k=0;k<4;++k){float Phi=PI*(r+((k==2||k==3)?1:0))/Rows;float Theta=2*PI*(s+((k==1||k==2)?1:0))/Segments;P.Add(Center+FVector(FMath::Sin(Phi)*FMath::Cos(Theta)*Size.X*.5f,FMath::Sin(Phi)*FMath::Sin(Theta)*Size.Y*.5f,FMath::Cos(Phi)*Size.Z*.5f));}Face({P[3],P[2],P[1],P[0]},Color);}
    }
    void Spike(FVector Start,FVector End,float Radius,FLinearColor Color,int32 Sides=6)
    {
        const FVector Axis=(End-Start).GetSafeNormal();FVector A,B;Axis.FindBestAxisVectors(A,B);TArray<FVector> Base;
        for(int32 i=0;i<Sides;++i){float P=2*PI*i/Sides;float Q=2*PI*(i+1)/Sides;FVector P0=Start+(A*FMath::Cos(P)+B*FMath::Sin(P))*Radius;FVector P1=Start+(A*FMath::Cos(Q)+B*FMath::Sin(Q))*Radius;Face({P0,P1,End},Color);Base.Insert(P0,0);}Face(Base,Color);
    }
    void Loft(const TArray<FVector>& Centers,const TArray<FVector2D>& Radii,FLinearColor Color,int32 Sides=10)
    {
        if(Centers.Num()<2||Centers.Num()!=Radii.Num())return;
        TArray<TArray<FVector>> Rings;
        for(int32 i=0;i<Centers.Num();++i){FVector Axis=(Centers[FMath::Min(i+1,Centers.Num()-1)]-Centers[FMath::Max(i-1,0)]).GetSafeNormal();FVector A,B;Axis.FindBestAxisVectors(A,B);TArray<FVector> Ring;for(int32 s=0;s<Sides;++s){float Phi=2*PI*s/Sides;Ring.Add(Centers[i]+A*(FMath::Cos(Phi)*Radii[i].X)+B*(FMath::Sin(Phi)*Radii[i].Y));}Rings.Add(Ring);}
        for(int32 r=0;r<Rings.Num()-1;++r)for(int32 s=0;s<Sides;++s){int32 n=(s+1)%Sides;Face({Rings[r][s],Rings[r][n],Rings[r+1][n],Rings[r+1][s]},Color);}
        TArray<FVector> First;for(int32 s=Sides-1;s>=0;--s)First.Add(Rings[0][s]);Face(First,Color);Face(Rings.Last(),Color);
    }
    void Upload(UProceduralMeshComponent* Mesh,UMaterialInterface* Material,bool Collision=false)
    {
        Mesh->CreateMeshSection_LinearColor(0,V,T,N,UV,C,Tangents,Collision);if(Material)Mesh->SetMaterial(0,Material);
    }
};
