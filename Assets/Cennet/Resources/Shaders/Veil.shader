Shader "Cennet/Veil"
{
  // full-screen ink flood used between chapters
  Properties{ _C("Color",Color)=(0,0,0,1) _T("Amount",Range(0,1))=0 _O("Origin",Vector)=(.5,.5,0,0) }
  SubShader
  {
    Tags{ "RenderType"="Transparent" "Queue"="Transparent+800" "RenderPipeline"="UniversalPipeline" }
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
      float4 _C,_O; float _T;
      CBUFFER_END
      struct A{ float3 p:POSITION; float2 u:TEXCOORD0; }; struct V{ float4 p:SV_POSITION; float2 u:TEXCOORD0; };
      V vert(A i){ V o; o.u=i.u; o.p=TransformObjectToHClip(i.p); return o; }
      float4 frag(V i):SV_Target
      {
        float2 p=(i.u-_O.xy)*float2(_ScreenParams.x/_ScreenParams.y,1); float d=length(p);
        float n=fbm(p*3.2)*.55+fbm(p*11)*.18; float r=_T*2.6-.05; float a=smoothstep(0,.05,r-d-n*(.25+.5*_T)+.1);
        a=max(a,smoothstep(.93,1,_T)); return float4(_C.rgb,a*_C.a*step(.001,_T));
      }
      ENDHLSL
    }
  }
}
