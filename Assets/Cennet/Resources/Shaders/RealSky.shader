Shader "Cennet/RealSky"
{
  // the sky over the courtyard: stars and a thin haze at night, a clear apricot morning
  SubShader
  {
    Tags{ "RenderType"="Background" "Queue"="Background" "RenderPipeline"="UniversalPipeline" }
    Pass
    {
      Tags{ "LightMode"="UniversalForward" } ZWrite Off Cull Off
      HLSLPROGRAM
      #pragma target 3.0
      #pragma vertex vert
      #pragma fragment frag
      #include "Real.hlsl"
      struct A{ float3 p:POSITION; }; struct V{ float4 p:SV_POSITION; float3 w:TEXCOORD0; };
      V vert(A i){ V o; o.w=TransformObjectToWorld(i.p); o.p=TransformWorldToHClip(o.w); return o; }
      float fbm3(float2 p){ return noise2(p)*.5+noise2(p*2.1+3)*.25+noise2(p*4.3+7)*.125+noise2(p*8.7+1)*.0625; }
      float4 frag(V i):SV_Target
      {
        float3 d=normalize(i.w-_WorldSpaceCameraPos); float h=saturate(d.y); float2 c=d.xz/(d.y+.25); float cl=fbm3(c*1.5+_GTime*.006); float3 N=lerp(float3(.055,.075,.150),float3(.008,.013,.045),pow(h,.55)); N+=float3(.030,.034,.060)*smoothstep(.42,.75,cl);
        float2 g=c*46; float2 id=floor(g); float s=hash1(id+3.3); float2 o=frac(g)-.5-.35*(float2(hash1(id+9.1),hash1(id+4.7))-.5); float st=smoothstep(.985-.35*0,1,s)*exp(-dot(o,o)*160)*(1.2+.8*sin(_GTime*(1+s*3)+s*90)); N+=st*float3(.9,.95,1.2)*(1-smoothstep(.45,.7,cl))*saturate(h*4); g=c*21+7; id=floor(g); s=hash1(id+1.7); o=frac(g)-.5; N+=step(.972,s)*exp(-dot(o,o)*260)*2.4*float3(1,.92,.8)*saturate(h*4);
        float3 D=lerp(float3(1.35,.86,.56),float3(.36,.56,.86),pow(h,.45)); D=lerp(D,float3(1.25,1.0,.86),smoothstep(.45,.75,cl)*.7); float3 sd=normalize(float3(-.23,.42,-.80)); D+=float3(1.6,.9,.45)*pow(saturate(dot(d,sd)),24);
        return float4(lerp(N,D,_Day),1);
      }
      ENDHLSL
    }
  }
}
