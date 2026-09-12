Shader "Astra/PixelVoxel"
{
    Properties
    {
        _BaseMap("Original Pixel Atlas", 2D) = "white" {}
        _MainTex("Original Pixel Atlas (compatibility)",2D)="white"{}
        _EmissionMap("Emission and Animation", 2D) = "black" {}
        _BaseColor("Tint", Color) = (1,1,1,1)
        _Cutoff("Cutout",Range(0,1))=.1
        _Surface("Transparent", Float)=0
        _SrcBlend("Source Blend",Float)=1
        _DstBlend("Destination Blend",Float)=0
        _ZWrite("Depth Write",Float)=1
        _Cull("Cull",Float)=2
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct A { float4 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; float4 color:COLOR; };
            struct V { float4 p:SV_POSITION; float2 uv:TEXCOORD0; float3 normal:TEXCOORD1; float3 world:TEXCOORD2; float4 color:COLOR; float fog:TEXCOORD3; };
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST, _BaseColor;
            float _Cutoff, _Surface;
            CBUFFER_END
            float _AstraAmbient;
            V vert(A i)
            {
                V o; o.p=TransformObjectToHClip(i.p.xyz); o.world=TransformObjectToWorld(i.p.xyz);
                o.normal=TransformObjectToWorldNormal(i.n); o.uv=TRANSFORM_TEX(i.uv,_BaseMap); o.color=i.color;
                o.fog=ComputeFogFactor(o.p.z); return o;
            }
            half4 frag(V i):SV_Target
            {
                half4 tex=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv)*_BaseColor;
                clip(tex.a-_Cutoff);
                half4 fx=SAMPLE_TEXTURE2D(_EmissionMap,sampler_EmissionMap,i.uv);
                Light l=GetMainLight();
                half3 n=normalize(i.normal);
                half sun=saturate(dot(n,l.direction))*.65;
                half3 ambient=max(SampleSH(n),half3(.20,.22,.25)*max(.06,_AstraAmbient));
                half3 light=ambient+sun*l.color;
                half wave=(sin(i.world.x*2.7+i.world.z*3.1+_Time.y*1.6)+sin(i.world.y*5-_Time.y*2))*.08;
                half3 rgb=tex.rgb*(light+fx.rgb*.75)*(1+wave*fx.a);
                half vertexShade=i.color.r+i.color.g+i.color.b<.01?1:max(.15,i.color.r);
                rgb*=vertexShade;
                rgb=MixFog(rgb,i.fog);
                return half4(rgb,tex.a);
            }
            ENDHLSL
        }
    }
}
