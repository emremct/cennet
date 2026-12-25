Shader "Cennet/Sky"
{
  // sky with printed clouds, a sun with a face-less halo of rays and a gold crescent on the other side
  Properties{ _Top("Top",Color)=(.2,.4,.8,1) _Low("Low",Color)=(.9,.8,.7,1) _Sun("Sun dir",Vector)=(0,.2,1,0) _SunC("Sun colour",Color)=(1,.7,.3,1) _Col("Colour",Float)=0 _Cloud("Clouds",Float)=1 }
  SubShader
  {
    Tags{ "RenderType"="Opaque" "Queue"="Background" "RenderPipeline"="UniversalPipeline" }
    Pass
    {
      Tags{ "LightMode"="UniversalForward" }
      ZWrite Off ZTest Always Cull Off
      HLSLPROGRAM
      #pragma target 3.0
      #pragma vertex vert
      #pragma fragment frag
      #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
      #include "Patterns.hlsl"
      CBUFFER_START(UnityPerMaterial)
      float4 _Top,_Low,_Sun,_SunC; float _Col,_Cloud;
      CBUFFER_END
      float _GTime;
      struct A{ float3 p:POSITION; }; struct V{ float4 p:SV_POSITION; float3 w:TEXCOORD0; };
      V vert(A i){ V o; o.w=TransformObjectToWorld(i.p); o.p=TransformWorldToHClip(o.w); return o; }
      float4 frag(V i):SV_Target
      {
        float3 d=normalize(i.w-_WorldSpaceCameraPos); float h=saturate(d.y*1.5+.12); float3 c=lerp(_Low.rgb,_Top.rgb,pow(h,.7)); float3 s=normalize(_Sun.xyz); float2 q=float2(dot(d,normalize(cross(float3(0,1,0),s))),d.y-s.y); float r=length(q),a=atan2(q.y,q.x);
        c+=_SunC.rgb*.55*exp(-r*3.2)*_Col; float rays=smoothstep(.35,.65,.5+.5*sin(a*24+sin(r*9-_GTime*.3)*.7)); float px=fwidth(r)+1e-4; float body=aa(r-.115,px);
        c=lerp(c,_SunC.rgb*1.25,rays*aa(r-.23-.03*sin(a*12+_GTime*.4),px)*(1-body)*.85*_Col); c=lerp(c,float3(.012,.009,.016),aa(abs(r-.135)-.0035,px)*_Col); c=lerp(c,_SunC.rgb*1.9,body*_Col); float sp=lineAt(r*34-a/6.2832,.10,fwidth(r)*34); c=lerp(c,float3(.35,.10,.01),sp*body*.7*step(.012,r)*_Col);
        // printed clouds: soft shapes with inked contour lines
        float2 cp=d.xz/max(d.y+.10,.05)*.9+float2(_GTime*.012,0); float m=fbm(cp)*.72+fbm(cp*2.7+4)*.28; float cl=smoothstep(.50,.56,m)*saturate(d.y*7)*_Cloud; float3 cc=lerp(float3(.95,.92,.86),float3(1,.96,.90),_Col); float ln=lineAt(m*26,.07,fwidth(m)*26)*step(.50,m)*saturate(1.6-fwidth(m)*30); cc=lerp(cc,lerp(float3(.35,.33,.36),float3(.10,.13,.32),_Col),ln*.75); c=lerp(c,cc,cl*.92);
        return float4(c,1);
      }
      ENDHLSL
    }
  }
}
