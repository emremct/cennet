Shader "Cennet/RealBody"
{
  // skin, cloth, eyes, metal and stones. _Kind: 0 things, 1 skin, 2 cloth, 3 eye, 4 lens or tear
  Properties{ _Base("Base",2D)="white"{} _Tint("Tint",Vector)=(1,1,1,1) _P("rough, metal, sss, spec",Vector)=(.5,0,0,1) _Kind("Kind",Float)=0 _Flush("Flush",Float)=0 _Wet("Wet",Float)=0 [Enum(UnityEngine.Rendering.BlendMode)] _S("Src",Float)=1 [Enum(UnityEngine.Rendering.BlendMode)] _D("Dst",Float)=0 _ZW("ZWrite",Float)=1 }
  SubShader
  {
    Tags{ "RenderType"="Opaque" "Queue"="Geometry+10" "RenderPipeline"="UniversalPipeline" }
    HLSLINCLUDE
    #include "Real.hlsl"
    TEXTURE2D(_Base); SAMPLER(sampler_Base);
    CBUFFER_START(UnityPerMaterial)
    float4 _Tint,_P; float _Kind,_Flush,_Wet,_S,_D,_ZW;
    CBUFFER_END
    struct A{ float3 p:POSITION; float3 n:NORMAL; float2 u:TEXCOORD0; float4 c:COLOR; };
    float3 sway(float3 w,float4 c){ if(_Kind>1.5&&_Kind<2.5){ float k=c.g*c.g; w+=float3(sin(_GTime*1.7+w.y*5+w.x*3),0,cos(_GTime*1.4+w.y*4))*.012*k+_Wind.xyz*k*.5; } return w; }
    ENDHLSL
    Pass
    {
      Tags{ "LightMode"="UniversalForward" } Cull Off Blend [_S] [_D] ZWrite [_ZW]
      HLSLPROGRAM
      #pragma target 3.0
      #pragma vertex vert
      #pragma fragment frag
      #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
      #pragma multi_compile_fragment _ _SHADOWS_SOFT
      struct V{ float4 p:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float2 u:TEXCOORD2; float4 c:COLOR; };
      V vert(A i){ V o; o.w=sway(TransformObjectToWorld(i.p),i.c); o.p=TransformWorldToHClip(o.w); o.n=TransformObjectToWorldNormal(i.n); o.u=i.u; o.c=i.c; return o; }
      float4 frag(V i):SV_Target
      {
        float3 n=normalize(i.n),v=normalize(_WorldSpaceCameraPos-i.w); if(dot(n,v)<0&&_Kind!=1) n=-n; float4 bs=SAMPLE_TEXTURE2D(_Base,sampler_Base,i.u); if(_Kind>4.5) clip(bs.a-.42); float3 al=(_Kind>4.5?1:bs.rgb)*_Tint.rgb; float ao=i.c.r,r=_P.x; bool skin=_Kind>.5&&_Kind<1.5,cloth=_Kind>1.5&&_Kind<2.5,eye=_Kind>2.5&&_Kind<3.5; float3 ns=n; float f0=.04;
        if(skin){ float face=i.c.g,lip=i.c.b; float2 q=i.u*float2(900,900); float pr=noise2(q)*.6+noise2(q*2.3)*.4; float2 gr=float2(noise2(q+float2(.6,0))-noise2(q-float2(.6,0)),noise2(q+float2(0,.6))-noise2(q-float2(0,.6))); ns=bump(n,i.w,i.u,normalize(float3(-gr*.16,1))); float bl=noise2(i.u*40)*.5+noise2(i.u*95)*.5; al*=lerp(float3(.93,.90,.89),float3(1.05,1.03,1.02),bl); al=lerp(al,al*float3(1.10,.80,.76),face*(.22+_Flush*.5)*smoothstep(.35,.75,bl+.15)); al=lerp(al,al*float3(1.04,.72,.72),lip*.55); r=lerp(.50,.40,face)+.08*(pr-.5); r=lerp(r,.30,lip*.6); r=lerp(r,.14,_Wet*face); f0=.032; }
        if(cloth){ float2 q=i.u*340; float wv=sin(q.x*6.283)*sin(q.y*6.283); al*=.96+.05*wv; r=.82; }
        if(eye){ float d=length(i.u-.5)*2; float pu=smoothstep(.40,.46,d); ao=1; r=.05; al*=lerp(1.0,.86,smoothstep(.3,.7,d)); }
        float sh=shadowAt(i.w,n); float3 dif=0,sp=0; Lit L[3]; L[0]=lamp(_L0P,_L0C,i.w); L[1]=lamp(_L1P,_L1C,i.w); L[2]=lamp(_L2P,_L2C,i.w);
        for(int k=0;k<3;k++){ float s=k==0?sh:1; float nl=dot(n,L[k].d); float3 d; if(skin){ float3 w=float3(.42,.16,.09)*1; d=saturate((nl+w)/((1+w)*(1+w)))*lerp(float3(s*.75+.25*s*s,s,s),1,.0); float3 bk=pow(saturate(dot(v,-normalize(L[k].d+n*.35))),4)*float3(.9,.20,.08)*.25*(1-ao*.4); d+=bk*s; } else if(cloth){ d=saturate((nl+.25)/1.56)*s+saturate(-nl)*.18; } else d=saturate(nl)*s;
          dif+=L[k].c*d; float fr; float a=ggx(ns,v,L[k].d,r,lerp(f0,.75,_P.y),fr); if(skin) a=a*.75+.25*ggx(ns,v,L[k].d,r*.62,f0,fr); if(cloth) a=pow(1-saturate(dot(n,v)),4)*.10*saturate(nl+.3); if(eye) a*=6; sp+=L[k].c*a*s; }
        float3 aoC=skin?pow(max(ao,.02),float3(.75,1.05,1.15)):ao; float3 amb=sky(n)*aoC; float fz=pow(1-saturate(dot(n,v)),5); float3 rf=reflect(-v,ns); float3 env=sky(rf)*(lerp(f0,.75,_P.y)+fz*.35*(1-r))*(1-r*.6)*lerp(ao,1,.3);
        float3 o=al*(1-_P.y)*(dif*lerp(1,aoC,.55)+amb)+(sp*lerp(ao,1,.35)+env)*lerp(1,al*1.5,_P.y)*_P.w; float a=1;
        if(_Kind>3.5&&_Kind<4.5){ o=(sp+env)*1.0; a=saturate(.03+fz*.3+dot(sp,.2))*_Tint.a; return float4(o*_Tint.a,a); }
        return float4(o,a);
      }
      ENDHLSL
    }
    Pass
    {
      Name "ShadowCaster" Tags{ "LightMode"="ShadowCaster" } ZWrite On ZTest LEqual ColorMask 0 Cull Off
      HLSLPROGRAM
      #pragma target 3.0
      #pragma vertex vs
      #pragma fragment fs
      float3 _LightDirection;
      float4 vs(A i):SV_POSITION{ float3 w=sway(TransformObjectToWorld(i.p),i.c); float3 n=TransformObjectToWorldNormal(i.n); float4 p=TransformWorldToHClip(ApplyShadowBias(w,n,_LightDirection)); 
        #if UNITY_REVERSED_Z
        p.z=min(p.z,UNITY_NEAR_CLIP_VALUE);
        #else
        p.z=max(p.z,UNITY_NEAR_CLIP_VALUE);
        #endif
        return p; }
      float4 fs():SV_Target{ return 0; }
      ENDHLSL
    }
    Pass
    {
      Name "DepthOnly" Tags{ "LightMode"="DepthOnly" } ZWrite On ColorMask R Cull Off
      HLSLPROGRAM
      #pragma target 3.0
      #pragma vertex vd
      #pragma fragment fd
      float4 vd(A i,out float2 u:TEXCOORD0):SV_POSITION{ u=i.u; return TransformWorldToHClip(sway(TransformObjectToWorld(i.p),i.c)); }
      float fd(float4 p:SV_POSITION,float2 u:TEXCOORD0):SV_Target{ clip(_ZW-.5); if(_Kind>4.5) clip(SAMPLE_TEXTURE2D(_Base,sampler_Base,u).a-.42); return p.z; }
      ENDHLSL
    }
  }
}
