Shader "Cennet/Land"
{
  // The quilt of the mind: a landscape divided into cells, each with its own zentangle and its own colour.
  // Colour arrives where she has flown.
  Properties
  {
    _Fly("fly z, x",Vector)=(0,0,0,0)
    _Wave("colour front",Float)=-50
    _All("all coloured",Float)=0
    _FogC("Fog",Color)=(.8,.8,.9,1)
    _FogC2("Fog grey",Color)=(.8,.8,.8,1)
    _Night("Night",Float)=0
  }
  SubShader
  {
    Tags{ "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
    Pass
    {
      Tags{ "LightMode"="UniversalForward" }
      ZWrite On ZTest LEqual Cull Off
      HLSLPROGRAM
      #pragma target 3.0
      #pragma vertex vert
      #pragma fragment frag
      #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
      #include "Patterns.hlsl"
      CBUFFER_START(UnityPerMaterial)
      float4 _Fly,_FogC,_FogC2; float _Wave,_All,_Night;
      CBUFFER_END
      float _GTime;
      float height(float2 p){ float r=abs(p.x+6*sin(p.y*.035)); float v=smoothstep(4,34,r); return -3.2+(vnoise(p*.055)*9+vnoise(p*.13+7)*3.2)*(.18+v*1.15)+v*4.5; }
      struct A{ float3 p:POSITION; }; struct V{ float4 p:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; };
      V vert(A i){ V o; float3 w=TransformObjectToWorld(i.p); w.y=height(w.xz); float e=.7; float hx=height(w.xz+float2(e,0)),hz=height(w.xz+float2(0,e)); o.n=normalize(float3(w.y-hx,e,w.y-hz)); o.w=w; o.p=TransformWorldToHClip(w); return o; }
      float3 hue(float h){ h=frac(h)*8; float3 c=float3(.55,.02,.19); if(h>1)c=float3(.87,.22,.03); if(h>2)c=float3(.015,.25,.26); if(h>3)c=float3(.92,.53,.02); if(h>4)c=float3(.10,.04,.30); if(h>5)c=float3(.80,.10,.18); if(h>6)c=float3(.21,.26,.02); if(h>7)c=float3(.03,.46,.38); return c; }
      float4 frag(V i):SV_Target
      {
        float2 p=i.w.xz; float dist=length(i.w-_WorldSpaceCameraPos); float px=max(length(ddx(p)),length(ddy(p)));
        // voronoi patchwork
        float2 q=p*.15+float2(fbm(p*.10),fbm(p*.10+9))*1.3; float2 c=floor(q); float d1=9,d2=9; float2 id=0,ce=0;
        for(int y=-1;y<=1;y++) for(int x=-1;x<=1;x++){ float2 g=c+float2(x,y); float2 o=g+.15+.7*h22(g+3.1); float d=length(q-o); if(d<d1){ d2=d1; d1=d; id=g; ce=o; } else if(d<d2) d2=d; }
        float seam=d2-d1; float3 h=float3(h21(id+.5),h21(id+17.1),h21(id+41.7)); float2 u=rot2(q-ce,h.x*6.28)*lerp(5,9,h.y);
        float k=inkPattern(1+floor(h.z*11.99),u); float fadeP=saturate(1.35-px*1.9); k=lerp(.33,k,fadeP);
        float rings=lineAt(seam*9,.12,px*.15*9)*step(seam,.30)*step(.10,seam); float edge=1-smoothstep(.030,.030+px*.3+.02,seam);
        float3 ink=float3(.012,.009,.016); float3 paper=float3(.86,.80,.68); float3 g1=lerp(paper,ink,k*.8);
        float3 base=hue(h.x),sec=h.y>.5?ink:hue(h.x+.37+h.y*.3); if(h.z>.86) base=float3(.90,.82,.66); float3 col=lerp(base,sec,k);
        // the front of the colour, uneven like watercolour
        float n=fbm(p*.16)*16; float ahead=_Wave-p.y+n-abs(p.x-_Fly.x)*.55; float cAmt=max(smoothstep(0,3,ahead),_All); float rim=smoothstep(0,1.2,ahead)*(1-smoothstep(1.2,4,ahead))*(1-_All);
        float3 o=lerp(g1,col,cAmt); o+=rim*float3(1.4,.85,.25); o=lerp(o,ink,saturate(edge+rings*.75*fadeP));
        float3 L=normalize(float3(-.45,.7,.35)); float nl=saturate(dot(i.n,L)); o*=lerp(.42,1.18,nl)*lerp(float3(.75,.78,1.05),float3(1.06,1,.93),nl);
        float contour=lineAt(i.w.y*.8,.035,length(float2(ddx(i.w.y),ddy(i.w.y)))*.8); o=lerp(o,ink,contour*.45*fadeP);
        float f=1-exp(-pow(dist*.0105,2.0)); float3 fc=lerp(_FogC2.rgb,_FogC.rgb,saturate(max(_All,_Wave*.004))); o=lerp(o,fc,f);
        return float4(o,1);
      }
      ENDHLSL
    }
  }
}
