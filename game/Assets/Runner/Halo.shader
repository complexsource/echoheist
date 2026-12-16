Shader "Runner/Halo"
{
 SubShader {
  Tags { "Queue"="Transparent" }
  Pass {
   Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 c:COLOR;};
   V vert(appdata_full i){V o; o.pos=UnityObjectToClipPos(i.vertex);o.uv=i.texcoord.xy;o.c=i.color;return o;}
   fixed4 frag(V v):SV_Target{
    // Offset UVs select a thin bubble/sonar rim within the existing sprite batch.
    if(v.uv.x>2.){
     float2 p=v.uv-float2(4.,0.);
     float a=abs(dot(p,p)-.78);
     return fixed4(v.c.rgb,v.c.a*(1.-smoothstep(.015,.19,a)));
    }
    float f=saturate(1-dot(v.uv,v.uv));
    return fixed4(v.c.rgb,v.c.a*f*f);
   }
   ENDCG
  }
 }
}
