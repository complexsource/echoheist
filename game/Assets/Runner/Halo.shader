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
    float f=saturate(1-dot(v.uv,v.uv));
    return fixed4(v.c.rgb,v.c.a*f*f);
   }
   ENDCG
  }
 }
}
