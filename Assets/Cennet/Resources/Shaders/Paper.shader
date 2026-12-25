Shader "Cennet/Paper"
{
  Properties
  {
    _A("Paper",Color)=(.93,.89,.80,1)
    _B("Shade",Color)=(.45,.36,.30,1)
    _Lamp("Lamp xy radius soft",Vector)=(0,0,6,8)
    _LampC("Lamp color",Color)=(1,.9,.7,1)
    _Wash1("Wash 1",Color)=(1,1,1,0)
    _Wash2("Wash 2",Color)=(1,1,1,0)
    _WashP("Wash scale off",Vector)=(.12,0,0,0)
    _Grain("Grain",Float)=1
    _Alpha("Alpha",Float)=1
    _Stars("Stars",Float)=0
  }
  SubShader
  {
    Tags{ "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
    Pass
    {
      Tags{ "LightMode"="UniversalForward" }
      Blend SrcAlpha OneMinusSrcAlpha ZWrite Off ZTest Always Cull Off
      HLSLPROGRAM
      #pragma target 3.0
      #pragma vertex vert
      #pragma fragment frag
      #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
      #include "Patterns.hlsl"
      CBUFFER_START(UnityPerMaterial)
      float4 _A,_B,_Lamp,_LampC,_Wash1,_Wash2,_WashP; float _Grain,_Alpha,_Stars;
      CBUFFER_END
      float _GTime;
      struct A{ float3 p:POSITION; }; struct V{ float4 p:SV_POSITION; float2 w:TEXCOORD0; };
      V vert(A i){ V o; float3 w=TransformObjectToWorld(i.p); o.w=w.xy; o.p=TransformWorldToHClip(w); return o; }
      float4 frag(V i):SV_Target
      {
        float2 w=i.w; float px=length(ddx(w));
        // paper relief lit from the lamp side
        float e=.012; float n0=fbm(w*9),n1=fbm(w*9+float2(e*9,0)),n2=fbm(w*9+float2(0,e*9)); float2 g=float2(n0-n1,n0-n2)*9;
        float2 L=_Lamp.xy-w; float d=length(L); L/=max(d,.01);
        float rel=dot(g,L)*.05*saturate(1-px*18);
        float fib=smoothstep(.80,.86,vnoise(rot2(w,vnoise(w*.7)*3)*float2(3,38)))*.035*saturate(1-px*30);
        float light=1-smoothstep(_Lamp.z*.15,_Lamp.w,d+ (fbm(w*.6)-.5)*.8);
        float3 c=lerp(_B.rgb,_A.rgb,light); c*=1+(rel-fib)*_Grain; c=lerp(c,c*_LampC.rgb,light);
        float2 q=w*_WashP.x+_WashP.yz; float f=fbm(q+fbm(q*1.7+3)*.9); float f2=fbm(q*1.3+11.3+fbm(q*2.1)*.8);
        float edge=smoothstep(.02,0,abs(f-.52))*.25; c=lerp(c,c*_Wash1.rgb,saturate(smoothstep(.48,.60,f)+edge)*_Wash1.a);
        edge=smoothstep(.02,0,abs(f2-.50))*.25; c=lerp(c,c*_Wash2.rgb,saturate(smoothstep(.47,.60,f2)+edge)*_Wash2.a);
        if(_Stars>0){ float2 sp=w*1.7; float2 id=floor(sp); float2 r=h22(id); float2 s=frac(sp)-.2-r*.6; float b=step(.72,r.x); float t=.5+.5*sin(_GTime*(1+2*r.y)+r.x*60);
          c+=_Stars*b*float3(1,.82,.45)*exp(-dot(s,s)*lerp(2600,900,r.y))*(.4+t); }
        c*=1+(h21(w*731.7)-.5)*.018*_Grain;
        return float4(c,_Alpha);
      }
      ENDHLSL
    }
  }
}
