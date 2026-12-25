Shader "Cennet/RealPage"
{
  // paper on the line (0), leaves of the tree (1), plain loose things (2)
  Properties{ _Base("Base",2D)="white"{} _Kind("Kind",Float)=0 _Tint("Tint",Vector)=(1,1,1,1) _Glow("Glow",Float)=1 _LitAll("All lit",Float)=0 }
  SubShader
  {
    Tags{ "RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" }
    Pass
    {
      Tags{ "LightMode"="UniversalForward" } Cull Off AlphaToMask On
      HLSLPROGRAM
      #pragma target 3.0
      #pragma vertex vert
      #pragma fragment frag
      #include "Real.hlsl"
      TEXTURE2D(_Base); SAMPLER(sampler_Base);
      CBUFFER_START(UnityPerMaterial)
      float4 _Tint; float _Kind,_Glow,_LitAll;
      CBUFFER_END
      struct A{ float3 p:POSITION; float3 n:NORMAL; float2 u:TEXCOORD0; float2 c0:TEXCOORD1; float4 c:COLOR; }; struct V{ float4 p:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float2 u:TEXCOORD2; float4 c:COLOR; float4 k:TEXCOORD3; }; float4 _Goal[5];
      V vert(A i)
      {
        V o; float3 w=TransformObjectToWorld(i.p); float2 ce=float2(-i.c0.x,-i.c0.y); float rd=i.c.r; float near=0;
        if(_Kind<.5){ float d=distance(ce,_Her.xz); near=saturate(1.35-d*.42); float h=i.c.g; float g=sin(_GTime*(.8+rd*.7)+rd*40)*.05+sin(_GTime*2.1+rd*17+w.x*2)*.015; w.z+=(g+near*.13*sin(_GTime*2.6+rd*9)*_Her.w)*h; w.x+=g*.3*h; w.y+=.02*h*abs(g); }
        else if(_Kind<1.5){ if(ce.x<1.25) w.y=-9; w+=float3(sin(_GTime*.9+ce.x*3+w.y*2),sin(_GTime*1.3+ce.y*4)*.5,cos(_GTime*.8+ce.y*3))*.025*i.c.g; }
        o.w=w; o.p=TransformWorldToHClip(w); o.n=TransformObjectToWorldNormal(i.n); o.u=i.u; o.c=i.c; float go=0; if(_Kind<.5) for(int q=0;q<5;q++) if(distance(ce,_Goal[q].xy)<.09) go=_Goal[q].z>.5?1:-1; o.k=float4(near,hash1(ce*7.7),go,0); return o;
      }
      float4 frag(V i):SV_Target
      {
        float4 b=SAMPLE_TEXTURE2D(_Base,sampler_Base,i.u); float3 n=normalize(i.n),v=normalize(_WorldSpaceCameraPos-i.w); if(dot(n,v)<0) n=-n; Lit a=lamp(_L0P,_L0C,i.w),c=lamp(_L1P,_L1C,i.w),e=lamp(_L2P,_L2C,i.w);
        float3 li=sky(n)+a.c*(saturate(dot(n,a.d))+.35*saturate(-dot(n,a.d)))+c.c*(saturate(dot(n,c.d))+.35*saturate(-dot(n,c.d)))+e.c*(saturate(dot(n,e.d))+.3*saturate(-dot(n,e.d)));
        if(_Kind<.5){ float on=max(i.k.x*i.k.x*(3-2*i.k.x)*.7,_LitAll); if(i.k.z>.5) on=1.35; else if(i.k.z<-.5) on=max(on,.75+.45*sin(_GTime*2.2)); float3 warm=lerp(float3(.55,.50,.60),float3(1.15,.86,.54),on); float edge=.92+.08*i.c.g; float3 ca=_WorldSpaceCameraPos,to=_Her.xyz+float3(0,1.25,0)-ca; float al=saturate(dot(i.w-ca,to)/dot(to,to)); float ra=length(i.w-ca-to*al); float see=al<.93?smoothstep(.30,.85,ra):1; see=min(see,smoothstep(.45,1.1,length(i.w-ca))); see=lerp(1,max(see,.0),step(.001,_Her.w)); float da=see>.98?1:saturate(see+(hash1(floor(i.p.xy)+.37)-.5)*.22); clip(da-.06); return float4(b.rgb*(li*.8+warm*lerp(.26,1.15,on)*_Glow*edge),da); }
        if(_Kind<1.5){ float al=(b.a-.4)/max(fwidth(b.a),.03)+.5; clip(al-.05); float3 q=b.rgb*_Tint.rgb; float l=dot(q,float3(.3,.6,.1)); if(i.k.y>.38) q=lerp(q,l*float3(2.6,1.35,4.2),.92); return float4(q*li*1.35,saturate(al)); }
        return float4(b.rgb*_Tint.rgb*li+_Tint.rgb*_Glow*_LitAll,1);
      }
      ENDHLSL
    }
  }
}
