Shader "Cennet/RealHair"
{
  Properties{ _Base("Strands",2D)="white"{} _C0("Dark",Vector)=(.02,.01,.01,1) _C1("Middle",Vector)=(.05,.03,.02,1) _C2("Light",Vector)=(.15,.08,.05,1) _Spec("Shine",Float)=1 _Cut("Cut",Float)=.45 }
  SubShader
  {
    Tags{ "RenderType"="TransparentCutout" "Queue"="AlphaTest+20" "RenderPipeline"="UniversalPipeline" }
    HLSLINCLUDE
    #include "Real.hlsl"
    TEXTURE2D(_Base); SAMPLER(sampler_Base);
    CBUFFER_START(UnityPerMaterial)
    float4 _C0,_C1,_C2; float _Spec,_Cut;
    CBUFFER_END
    struct A{ float3 p:POSITION; float3 n:NORMAL; float2 u:TEXCOORD0; float4 c:COLOR; };
    float3 sway(float3 w,float4 c){ float k=c.b*c.b; return w+(float3(sin(_GTime*1.3+w.y*7+c.g*9),0,cos(_GTime*1.1+w.y*6+c.g*7))*.0035+_Wind.xyz*.35)*k; }
    ENDHLSL
    Pass
    {
      Tags{ "LightMode"="UniversalForward" } Cull Off AlphaToMask On
      HLSLPROGRAM
      #pragma target 3.0
      #pragma vertex vert
      #pragma fragment frag
      #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
      #pragma multi_compile_fragment _ _SHADOWS_SOFT
      struct V{ float4 p:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float2 u:TEXCOORD2; float4 c:COLOR; };
      V vert(A i){ V o; o.w=sway(TransformObjectToWorld(i.p),i.c); o.p=TransformWorldToHClip(o.w); o.n=TransformObjectToWorldNormal(i.n); o.u=i.u; o.c=i.c; return o; }
      float kk(float3 t,float3 n,float3 v,float3 l,float sh,float e){ float3 T=normalize(t+n*sh); float3 h=normalize(l+v); float d=dot(T,h); return smoothstep(-1,0,d)*pow(sqrt(max(0,1-d*d)),e); }
      float4 frag(V i):SV_Target
      {
        float4 s=SAMPLE_TEXTURE2D(_Base,sampler_Base,i.u); s.a*=smoothstep(1.0,.93,i.u.y); float a=(s.a-_Cut)/max(fwidth(s.a),.02)+.5; clip(a-.05);
        float3 n=normalize(i.n),v=normalize(_WorldSpaceCameraPos-i.w); float3 dx=ddx(i.w),dy=ddy(i.w); float2 ux=ddx(i.u),uy=ddy(i.u); float3 t=dx*uy.x-dy*ux.x; t=t/max(length(t),1e-7); if(t.y>0) t=-t; // along the strand
        float tone=saturate(s.r*i.c.g*1.25); float3 al=tone<.5?lerp(_C0.rgb,_C1.rgb,tone*2):lerp(_C1.rgb,_C2.rgb,tone*2-1); al=lerp(al,_C0.rgb,.35*(1-i.c.b)*step(i.c.a,.1)); float ao=lerp(.22,1,i.c.r)*lerp(.55,1,i.c.a); float sh=shadowAt(i.w,n*2.5); sh=lerp(sh,1,.22); float3 o=sky(n)*al*ao*1.1; float j=s.r-.5;
        Lit L[3]; L[0]=lamp(_L0P,_L0C,i.w); L[1]=lamp(_L1P,_L1C,i.w); L[2]=lamp(_L2P,_L2C,i.w);
        for(int k=0;k<3;k++){ float q=k==0?sh:1; float nl=dot(n,L[k].d); float d=saturate(lerp(.18,1,nl*.75+.25)); float tl=sqrt(saturate(1-pow(dot(t,L[k].d),2))); float p1=kk(t,n,v,L[k].d,-.10+j*.25,120)*.22,p2=kk(t,n,v,L[k].d,.12+j*.3,22)*.55; float back=pow(saturate(dot(-v,L[k].d)),6)*.9*i.c.a; o+=L[k].c*q*ao*(al*d*tl*.9+(p1*.10+p1*al*1.2+p2*al*2.0)*_Spec*saturate(nl+.45)+al*back*1.6); }
        return float4(o,saturate(a));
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
      float3 _LightDirection; struct V{ float4 p:SV_POSITION; float2 u:TEXCOORD0; };
      V vs(A i){ V o; float3 w=sway(TransformObjectToWorld(i.p),i.c); float4 p=TransformWorldToHClip(ApplyShadowBias(w,TransformObjectToWorldNormal(i.n),_LightDirection));
        #if UNITY_REVERSED_Z
        p.z=min(p.z,UNITY_NEAR_CLIP_VALUE);
        #else
        p.z=max(p.z,UNITY_NEAR_CLIP_VALUE);
        #endif
        o.p=p; o.u=i.u; return o; }
      float4 fs(V i):SV_Target{ clip(SAMPLE_TEXTURE2D(_Base,sampler_Base,i.u).a-.5); return 0; }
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
      float fd(float4 p:SV_POSITION,float2 u:TEXCOORD0):SV_Target{ clip(SAMPLE_TEXTURE2D(_Base,sampler_Base,u).a-.5); return p.z; }
      ENDHLSL
    }
  }
}
