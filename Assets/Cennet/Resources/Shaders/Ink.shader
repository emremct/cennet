Shader "Cennet/Ink"
{
  Properties
  {
    _Clock("Clock",Float)=0
    _Alpha("Alpha",Float)=1
    _Tint("Tint",Color)=(1,1,1,1)
    _Mono("Mono",Float)=0
    _Boil("Boil",Float)=1
    _Glow("Glow",Float)=1
    _Rise("Rise",Float)=100000
    _RiseW("Rise softness",Float)=.5
    _FogC("Fog color",Color)=(0,0,0,0)
    _Fog("Fog",Vector)=(1000,2000,0,0)
    [Enum(UnityEngine.Rendering.CompareFunction)] _ZT("ZTest",Float)=8
    _ZW("ZWrite",Float)=0
  }
  SubShader
  {
    Tags{ "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
    Pass
    {
      Tags{ "LightMode"="UniversalForward" }
      Blend One OneMinusSrcAlpha
      ZWrite [_ZW] ZTest [_ZT] Cull Off
      HLSLPROGRAM
      #pragma target 3.0
      #pragma vertex vert
      #pragma fragment frag
      #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
      #include "Patterns.hlsl"
      CBUFFER_START(UnityPerMaterial)
      float _Clock,_Alpha,_Mono,_Boil,_Glow,_ZT,_ZW,_Rise,_RiseW; float4 _Tint,_FogC,_Fog;
      CBUFFER_END
      float _GTime;   // global time, set by the game
      struct A{ float3 p:POSITION; float4 o:TANGENT; float4 c:COLOR; float4 a:TEXCOORD0; float4 b:TEXCOORD1; float4 d:TEXCOORD2; };
      struct V{ float4 p:SV_POSITION; float4 c:COLOR; float4 a:TEXCOORD0; float4 b:TEXCOORD1; float4 d:TEXCOORD2; float4 e:TEXCOORD3; float2 op:TEXCOORD4; };
      V vert(A i)
      {
        V o; float3 p=i.p;
        // hand-drawn boil: the line is redrawn eight times a second
        float st=floor(_GTime*7.0); float amp=i.b.z*_Boil*.012;
        float2 bn=float2(sin(p.x*5.1+p.y*3.3+st*12.9),sin(p.y*4.7-p.x*2.9+st*7.7)); p.xy+=bn*amp;
        float hw=i.o.w; float live=_Clock-i.b.x;
        float grow=hw>0?smoothstep(-.02,.35,live):1; // fresh ink swells into the paper
        float4 cs0=TransformObjectToHClip(p);
        float scale=length(float3(UNITY_MATRIX_M[0][0],UNITY_MATRIX_M[1][0],UNITY_MATRIX_M[2][0]));
        float px=cs0.w*2/(abs(UNITY_MATRIX_P[1][1])*_ScreenParams.y)/max(scale,1e-4);
        float w=hw*lerp(.35,1,grow); float thin=1;
        if(hw>0){ float mn=px*.55; thin=saturate(w/mn); w=max(w,mn); }
        float ew=hw>0?w+px:0;
        p.xy+=i.o.xy*ew;
        o.p=TransformObjectToHClip(p); o.op=p.xy;
        o.c=i.c; o.a=i.a; o.b=i.b; o.d=i.d;
        o.a.y=hw>0?i.o.z*ew/w:i.a.y;
        o.e=float4(hw>0?w/px:0, thin, o.p.w, hw>0?1:0);
        return o;
      }
      float4 frag(V i):SV_Target
      {
        float live=_Clock-i.b.x; float dead=i.b.y-_Clock;
        float kind=i.b.w; float seed=i.a.w; float3 c=i.c.rgb; float al=i.c.a;
        if(i.e.w>.5){ // stroke
          float v=i.a.y; float cov=saturate((1-abs(v))*i.e.x+.5)*i.e.y;
          al*=cov*saturate(live*30);
          if(kind>2.5&&kind<3.5){ // crayon: broken, waxy
            float g=vnoise(float2(i.a.x*34+seed*9,v*3+seed)); float g2=vnoise(float2(i.a.x*9,v*9+seed*5));
            al*=smoothstep(.22,.5,g*.6+g2*.55+(1-abs(v))*.22); }
          else if(kind>1.5&&kind<2.5){ // gold gel pen: small sparks
            float s=vnoise(float2(i.a.x*60+seed*50,v*4)); float tw=.5+.5*sin(_GTime*2.3+i.a.x*5+seed*40);
            c*=.86+.28*s+1.3*pow(s,8)*tw+.35*saturate(1-abs(v)*1.6); c*=_Glow; }
          else if(kind>3.5){ c*=_Glow; al*=pow(saturate(1-abs(v)),1.4); }
          else { // ink pools at the edges and thins in the middle
            float g=vnoise(float2(i.a.x*7+seed*31,seed*7)); c+=(.05*g)*(1-abs(v))*saturate(i.e.x*.2); }
          if(i.a.z>.5){ float k=inkPattern(i.a.z,float2(i.a.x,v*i.d.w)); c=lerp(c,i.d.rgb,k); }
        } else { // fill
          if(kind>4.5){ float q=saturate(1-length(i.a.xy)); al*=q*q; }
          else { float r=saturate(live*2.2); float n=vnoise(i.a.xy*6+seed*13); al*=smoothstep(n*.8,n*.8+.2,r); }
          if(i.a.z>98.5) c=leafPrint(i.a.xy,c);
          else if(i.a.z>.5){ float k=inkPattern(i.a.z,i.a.xy); c=lerp(c,i.d.rgb,k*i.d.w); }
          else if(kind>.5&&kind<1.5){ // watercolor wash
            float f=fbm(i.a.xy*2.3+seed*20); al*=.55+.75*f; c*=.92+.16*fbm(i.a.xy*5+seed); }
          if(kind>1.5) c*=_Glow;
        }
        al*=saturate(dead*3); al*=smoothstep(0,.12,_Rise-i.op.y-(vnoise(i.op*3.1)-.5)*_RiseW);
        float l=dot(c,float3(.3,.59,.11)); c=lerp(c,l.xxx,_Mono); c*=_Tint.rgb; al*=_Tint.a*_Alpha;
        float f=saturate((i.e.z-_Fog.x)/max(_Fog.y-_Fog.x,.01)); c=lerp(c,_FogC.rgb,f*_FogC.a); al*=1-f*(1-_FogC.a)*_Fog.z;
        clip(al-.002);
        return float4(c*al,al);
      }
      ENDHLSL
    }
  }
}
