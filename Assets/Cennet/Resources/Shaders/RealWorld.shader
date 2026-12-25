Shader "Cennet/RealWorld"
{
  // walls, wood and things: real materials under light that was traced beforehand, for a night and for a morning
  Properties{ _Base("Base",2D)="white"{} _Nor("Normal",2D)="bump"{} _Rough("Roughness",2D)="white"{} _LM("Night light",2D)="black"{} _LM2("Morning light",2D)="black"{} _Tint("Tint",Vector)=(1,1,1,1) _P("scale, bump, rough, metal",Vector)=(1,1,1,0) _Emit("Emission",Vector)=(0,0,0,0) _Alpha("Alpha clip",Float)=0 }
  SubShader
  {
    Tags{ "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
    Pass
    {
      Tags{ "LightMode"="UniversalForward" } Cull Off
      HLSLPROGRAM
      #pragma target 3.0
      #pragma vertex vert
      #pragma fragment frag
      #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
      #pragma multi_compile_fragment _ _SHADOWS_SOFT
      #include "Real.hlsl"
      TEXTURE2D(_Base); SAMPLER(sampler_Base); TEXTURE2D(_Nor); SAMPLER(sampler_Nor); TEXTURE2D(_Rough); SAMPLER(sampler_Rough); TEXTURE2D(_LM); SAMPLER(sampler_LM); TEXTURE2D(_LM2); SAMPLER(sampler_LM2);
      CBUFFER_START(UnityPerMaterial)
      float4 _Tint,_P,_Emit; float _Alpha;
      CBUFFER_END
      struct A{ float3 p:POSITION; float3 n:NORMAL; float2 u:TEXCOORD0; float2 l:TEXCOORD1; };
      struct V{ float4 p:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float4 u:TEXCOORD2; };
      V vert(A i){ V o; o.w=TransformObjectToWorld(i.p); o.p=TransformWorldToHClip(o.w); o.n=TransformObjectToWorldNormal(i.n); o.u=float4(i.u*_P.x,i.l); return o; }
      float4 frag(V i):SV_Target
      {
        float4 b=SAMPLE_TEXTURE2D(_Base,sampler_Base,i.u.xy); if(_Alpha>.5) clip(b.a-.4); float3 al=b.rgb*_Tint.rgb; float3 g=normalize(i.n),v=normalize(_WorldSpaceCameraPos-i.w); if(dot(g,v)<0) g=-g;
        float3 t=SAMPLE_TEXTURE2D(_Nor,sampler_Nor,i.u.xy).xyz*2-1; t.xy*=_P.y; float3 n=bump(g,i.w,i.u.xy,t); float r=clamp(SAMPLE_TEXTURE2D(_Rough,sampler_Rough,i.u.xy).g*_P.z,.06,1);
        float3 a=SAMPLE_TEXTURE2D(_LM,sampler_LM,i.u.zw).rgb,c=SAMPLE_TEXTURE2D(_LM2,sampler_LM2,i.u.zw).rgb; float3 lm=lerp(a*a*8,c*c*8,_Day)*_Expo;
        Lit L[3]; L[0]=lamp(_L0P,_L0C,i.w); L[1]=lamp(_L1P,_L1C,i.w); L[2]=lamp(_L2P,_L2C,i.w); float sh=shadowAt(i.w,g); float3 sp=0; float num=0,den=0; float lum=dot(lm,float3(.3,.6,.1));
        for(int k=0;k<3;k++){ float fr; float w=dot(L[k].c,float3(.3,.6,.1)); num+=w*saturate(dot(n,L[k].d)); den+=w*saturate(dot(g,L[k].d)); sp+=L[k].c*ggx(n,v,L[k].d,r,lerp(.04,.8,_P.w),fr)*(k==0?sh:1); }
        float nm=lerp(1,clamp((num+.15*den+1e-4)/(den*1.15+1e-4),.35,1.7),saturate(den*3)*.8); nm*=.85+.15*saturate(dot(n,g))+.12*(n.y-g.y);
        float gate=saturate(lum*2.2); float3 F=lerp(.04,al,_P.w)+pow(1-saturate(dot(n,v)),5)*.5*(1-r); float3 o=al*(1-_P.w*.85)*lm*nm*lerp(.38,1,sh)+sp*gate*lerp(1,al*1.6,_P.w)+F*lm*(.6+1.6*_P.w)*(1-r*.7)+_Emit.rgb;
        return float4(o,1);
      }
      ENDHLSL
    }
    Pass
    {
      Name "DepthOnly" Tags{ "LightMode"="DepthOnly" } ZWrite On ColorMask R Cull Off
      HLSLPROGRAM
      #pragma target 3.0
      #pragma vertex vd
      #pragma fragment fd
      #include "Real.hlsl"
      float4 vd(float3 p:POSITION):SV_POSITION{ return TransformWorldToHClip(TransformObjectToWorld(p)); }
      float fd(float4 p:SV_POSITION):SV_Target{ return p.z; }
      ENDHLSL
    }
  }
}
