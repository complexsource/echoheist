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
   float4 _Gate;
   float _District,_Motion,_Shift;
   struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
   V vert(appdata_base v){ V o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.texcoord.xy; return o; }
   fixed4 frag(V v):SV_Target{
    float2 p=float2(v.uv.x,1-v.uv.y)*float2(1672,941);
    float art=step(.5,_District)*(1-step(1.5,_District)+step(2.5,_District));
    half3 c=tex2D(_MainTex,v.uv+float2(_Shift*(.6+.4*v.uv.y),0)*art*_Motion).rgb;
    float2 q2=(v.uv-.5)*float2(1.18,1);
    c*=1-.34*smoothstep(.26,.65,length(q2));
    c=lerp(c,dot(c,half3(.25,.6,.15)).xxx,.08);
    c*=half3(.91,.945,.99);
    half band=saturate(1-abs(v.uv.y-.17)*6.);
    c+=half3(.014,.038,.068)*band;
    if(art*_Motion>.5){
    float mist=sin(6*v.uv.x+_Moment*.35)*.025;
    c+=art*_Motion*half3(.018,.049,.068)*(1-smoothstep(.07,.41+mist,v.uv.y));
    float2 ship=p-float2(frac(_Moment*.034)*2020-170,139+sin(_Moment*.43)*13);
    c+=_Motion*art*half3(.17,.7,1)*saturate(1-length(ship/float2(61,2.4)))*.9;
    }
    float2 q=p-_Gate.xy;
    if(dot(q,q)<10816.0){
    float mask=1-smoothstep(70.,104.,length(q));
    float glow=.5+.5*cos(length(q)*.1-_Moment*4*_Motion);
    c+=_Unlocked*half3(.03,.27,.22)*mask*glow;
    c+=half3(.14,.83,.7)*glow*mask*.32;
    c=lerp(c,c*.55+half3(.08,.06,.13),mask*(1-_Unlocked)*.87);
    }
    if(_Heat>.5 && _Motion>.5){
    // Warm light from the furnace and reflected sky light change independently.
    float flicker=.065*sin(_Moment*5+p.x*.022)+.047*cos(_Moment*8+p.y*.051);
    float heat=saturate(c.r-c.b)*saturate((p.y-550)/200.);
    c+=_Heat*heat*float3(.3,1,.18)*(flicker+.035);
    c+=_Heat*float3(.11,.048,.006)*(.6+.4*sin(_Moment*3))*saturate(1-length(p-float2(1055,198))/274);
    }
    return fixed4(c,1);
   }
   ENDCG
  }
 }
}
