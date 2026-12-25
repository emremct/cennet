#ifndef CENNET_REAL
#define CENNET_REAL
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
// three lamps, a sky and the hour of the day; set by Real.cs
float4 _L0P,_L0C,_L1P,_L1C,_L2P,_L2C,_SkyUp,_SkyDn,_Her,_Wind; float _Day,_GTime,_ShadowI,_Expo;
struct Lit{ float3 d; float3 c; };
Lit lamp(float4 p,float4 c,float3 w){ Lit l; if(p.w<.5){ l.d=normalize(p.xyz); l.c=c.rgb; } else { float3 v=p.xyz-w; float q=dot(v,v); l.d=v/sqrt(q); l.c=c.rgb/(q+c.a); } return l; }
float shadowAt(float3 w,float3 n){
  #if defined(_MAIN_LIGHT_SHADOWS)
  float4 sc=TransformWorldToShadowCoord(w+n*.004); float s=MainLightRealtimeShadow(sc); float3 e=w-_WorldSpaceCameraPos; return lerp(1,s,_ShadowI*saturate(6-length(e)*.8));
  #else
  return 1;
  #endif
}
float ggx(float3 n,float3 v,float3 l,float r,float f0,out float fr){ float3 h=normalize(v+l); float a=max(r*r,.002),a2=a*a; float nh=saturate(dot(n,h)),nv=saturate(dot(n,v))+.02,nl=saturate(dot(n,l)); float d=a2/(3.1416*pow(nh*nh*(a2-1)+1,2)); fr=f0+(1-f0)*pow(1-saturate(dot(v,h)),5); float k=(r+1)*(r+1)/8; float g=1/(4*(nl*(1-k)+k)*(nv*(1-k)+k)); return min(d*g*fr,24)*nl; }
float3 sky(float3 n){ return lerp(_SkyDn.rgb,_SkyUp.rgb,n.y*.5+.5); }
// tangent space from the screen: no tangents to store
float3 bump(float3 n,float3 w,float2 uv,float3 t){ float3 dx=ddx(w),dy=ddy(w); float2 ux=ddx(uv),uy=ddy(uv); float3 a=cross(dy,n),b=cross(n,dx); float3 T=a*ux.x+b*uy.x,B=a*ux.y+b*uy.y; float m=rsqrt(max(max(dot(T,T),dot(B,B)),1e-20)); return normalize(T*m*t.x+B*m*t.y+n*t.z); }
float hash1(float2 p){ p=frac(p*float2(123.34,345.45)); p+=dot(p,p+34.345); return frac(p.x*p.y); }
float noise2(float2 p){ float2 i=floor(p),f=frac(p); f=f*f*(3-2*f); return lerp(lerp(hash1(i),hash1(i+float2(1,0)),f.x),lerp(hash1(i+float2(0,1)),hash1(i+1),f.x),f.y); }
#endif
