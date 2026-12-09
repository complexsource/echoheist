Shader "Runner/Stage"
{
 Properties { _MainTex ("Paint", 2D)="white"{} }
 SubShader {
  Tags { "Queue"="Geometry" }
  Pass {
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float _Heat, _Moment, _Unlocked;
   struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
   V vert(appdata_base v){ V o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.texcoord.xy; return o; }
   fixed4 frag(V v):SV_Target{
    float2 p=float2(v.uv.x,1-v.uv.y)*float2(1672,941);
    half3 c=tex2D(_MainTex,v.uv).rgb;
    float2 q=p-lerp(float2(1567,164),float2(192,145),_Heat);
    float mask=1-smoothstep(70.,104.,length(q));
    float glow=.5+.5*cos(length(q)*.1-_Moment*4);
    c+=half3(.14,.83,.7)*glow*mask*.32;
    c=lerp(c,c*.55+half3(.08,.06,.13),mask*(1-_Unlocked)*.87);
    // Warm light from the furnace and reflected sky light change independently.
    float flicker=.065*sin(_Moment*5+p.x*.022)+.047*cos(_Moment*8+p.y*.051);
    float heat=saturate(c.r-c.b)*saturate((p.y-550)/200.);
    c+=_Heat*heat*float3(.3,1,.18)*(flicker+.035);
    c+=_Heat*float3(.11,.048,.006)*(.6+.4*sin(_Moment*3))*saturate(1-length(p-float2(1055,198))/274);
    return fixed4(c,1);
   }
   ENDCG
  }
 }
}
