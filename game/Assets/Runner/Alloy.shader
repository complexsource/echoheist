Shader "Runner/Alloy"
{
 Properties { [HideInInspector] _Src ("Source", Float)=1 [HideInInspector] _Dst ("Destination", Float)=0 }
 SubShader {
  Tags { "Queue"="Geometry+2" }
  Pass {
   Cull Off
   Blend [_Src] [_Dst]
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   float4x4 _Rig[26];
   float _Ghost, _Hot, _Flash, _Variant;
   float4 _Suit,_Armor,_Optic,_Copy;
   float _Rival;
   struct V { float4 pos:SV_POSITION; float3 norm:TEXCOORD0; fixed4 c:COLOR; float2 info:TEXCOORD1; };
   V vert(appdata_full v){
    V o;
    int k=(int)(v.texcoord.x+.5);
    float4 p=mul(_Rig[k],v.vertex);
    o.pos=UnityObjectToClipPos(p);
    o.norm=UnityObjectToWorldNormal(mul((float3x3)_Rig[k],v.normal));
    o.c=v.color; o.info=float2(v.texcoord.y,p.y); return o;
   }
   fixed4 frag(V v):SV_Target{
    half3 n=normalize(v.norm);
    half3 key=normalize(half3(-.44,.81,-.44));
    half3 view=half3(0,0,-1);
    half d=max(0,dot(n,key));
    half back=max(0,dot(n,normalize(half3(.52,.74,.42))));
    half rim=1-saturate(-n.z); rim=rim*rim*rim;
    half shine=pow(max(0,dot(n,normalize(key+view))),32);
    half3 ambient=lerp(half3(.42,.45,.63),half3(.95,.67,.51),_Hot*saturate(-n.y+.1));
    half3 paint=v.c.rgb;
    if (_Variant>.5 && paint.r>.52 && paint.g<.29 && paint.b<.34 && v.info.x<.2)
     paint=_Variant<1.5 ? half3(.13,.39,.91) : _Variant<2.5 ? half3(.99,.31,.07) : _Variant<3.5 ? half3(.69,.11,.97) : half3(1,.61,.09);
    if (_Suit.a>.5 && paint.r>.92 && paint.g>.35 && paint.g<.62 && paint.b<.16 && v.info.x<.5) paint=_Suit.rgb;
    if (_Armor.a>.5 && min(paint.r,min(paint.g,paint.b))>.89) paint=_Armor.rgb;
    if (_Optic.a>.5 && paint.r<.4 && paint.g>.79 && paint.b>.85 && v.info.x>.6) paint=_Optic.rgb;
    half3 c=paint*(ambient+half3(.74,.66,.55)*d) + shine*.46 + back*back*half3(.43,.62,.98) + rim*half3(.22,.23,.37);
    c+=pow(saturate(dot(n,half3(.83,.5,-.24))),8)*half3(.66,.37,.15);
    // Cool edge on the shell, warm bounce under the feet.
    half hero=step(.5,_Optic.a);
    c+=hero*(half3(.08,.26,.28)*rim*saturate(n.x+.4)+half3(.16,.06,.025)*saturate(-n.y));
    c=lerp(c,paint,v.info.x);
    if(_Ghost>.5)c=lerp(c,_Copy.rgb*half3(.7,.45,.94)+half3(.4,.46,.45)*(d*.58+rim*1.9+v.info.x)+.09*sin(v.info.y*1.15)+rim*_Copy.rgb*.14,_Ghost);
    c+=_Flash*.58;
    return fixed4(c,1-.22*_Ghost-.37*_Rival);
   }
   ENDCG
  }
 }
}
