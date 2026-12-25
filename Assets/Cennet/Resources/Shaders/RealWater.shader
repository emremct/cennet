Shader "Cennet/RealWater"
{
  // a finger of still water: the mirror picture from a second camera, broken by her steps
  Properties{ _Mirror("Mirror",2D)="black"{} }
  SubShader
  {
    Tags{ "RenderType"="Transparent" "Queue"="Transparent-50" "RenderPipeline"="UniversalPipeline" }
    Pass
    {
      Tags{ "LightMode"="UniversalForward" } Blend One OneMinusSrcAlpha ZWrite Off Cull Off
      HLSLPROGRAM
      #pragma target 3.0
      #pragma vertex vert
      #pragma fragment frag
      #include "Real.hlsl"
      TEXTURE2D(_Mirror); SAMPLER(sampler_Mirror); float4 _Rip[10];
      struct A{ float3 p:POSITION; }; struct V{ float4 p:SV_POSITION; float3 w:TEXCOORD0; float4 s:TEXCOORD1; };
      V vert(A i){ V o; o.w=TransformObjectToWorld(i.p); o.p=TransformWorldToHClip(o.w); o.s=ComputeScreenPos(o.p); return o; }
      float4 frag(V i):SV_Target
      {
        float2 p=i.w.xz; float t=_GTime; float2 g=0; float e=.03; float2 q=p*2.1; float n0=noise2(q+t*.22)+.5*noise2(q*2.7-t*.3); g+=float2(noise2(q+float2(e,0)+t*.22)+.5*noise2((q+float2(e,0))*2.7-t*.3)-n0,noise2(q+float2(0,e)+t*.22)+.5*noise2((q+float2(0,e))*2.7-t*.3)-n0)/e*.010; float cr=0;
        for(int k=0;k<10;k++){ float a=t-_Rip[k].z; if(a<0||a>3.2) continue; float2 d=p-_Rip[k].xy; float r=length(d)+1e-4; float x=r-a*.62; float s=exp(-x*x*70)*exp(-a*1.3)*_Rip[k].w; g+=d/r*sin(x*46)*s*.16; cr+=s*.5; }
        float3 v=normalize(_WorldSpaceCameraPos-i.w); float3 n=normalize(float3(-g.x,1,-g.y)); float2 u=i.s.xy/i.s.w+n.xz*float2(.35,.5)/(1+.25*i.s.w); float3 m=SAMPLE_TEXTURE2D(_Mirror,sampler_Mirror,u).rgb; float f=.05+.95*pow(1-saturate(dot(n,v)),4.0); f=saturate(f*1.25+.06); float3 o=m*f; float fr; for(int j=0;j<2;j++){ Lit l=lamp(j==0?_L0P:_L1P,j==0?_L0C:_L1C,i.w); o+=l.c*ggx(n,v,l.d,.12,.03,fr)*.5; } o+=float3(.9,.8,.6)*cr*.03;
        return float4(o,saturate(f*.85+.30));
      }
      ENDHLSL
    }
  }
}
