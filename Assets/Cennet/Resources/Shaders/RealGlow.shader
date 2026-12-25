Shader "Cennet/RealGlow"
{
  // light without a body: sparks (uv round) and shafts (alpha of the colour above 1 means shaft)
  SubShader
  {
    Tags{ "RenderType"="Transparent" "Queue"="Transparent+20" "RenderPipeline"="UniversalPipeline" }
    Pass
    {
      Tags{ "LightMode"="UniversalForward" } Cull Off ZWrite Off Blend One One
      HLSLPROGRAM
      #pragma target 3.0
      #pragma vertex vert
      #pragma fragment frag
      #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
      struct A{ float3 p:POSITION; float4 c:COLOR; float2 u:TEXCOORD0; float2 k:TEXCOORD1; }; struct V{ float4 p:SV_POSITION; float4 c:COLOR; float2 u:TEXCOORD0; float2 k:TEXCOORD1; float d:TEXCOORD2; };
      V vert(A i){ V o; float3 w=TransformObjectToWorld(i.p); o.p=TransformWorldToHClip(w); o.c=i.c; o.u=i.u; o.k=i.k; o.d=distance(w,_WorldSpaceCameraPos); return o; }
      float4 frag(V i):SV_Target
      {
        float2 q=i.u*2-1; float a; if(i.k.x<.5){ float r=dot(q,q); a=saturate(1-r); a=a*a*a+.8*exp(-r*30); } else { float x=saturate(1-abs(q.x)); a=x*x*(3-2*x)*smoothstep(0,.22,i.u.y)*smoothstep(1,.55,i.u.y); }
        return float4(i.c.rgb*i.c.a*a*smoothstep(.25,.9,i.d),0);
      }
      ENDHLSL
    }
  }
}
