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
   float4 _Gate, _Framing;
   float _District,_Motion,_Shift;
   struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
   V vert(appdata_base v){ V o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.texcoord.xy; return o; }
   fixed4 frag(V v):SV_Target{
    float2 p=float2(v.uv.x,1-v.uv.y)*float2(1672,941);
    float art=step(.5,_District)*(1-step(1.5,_District)+step(2.5,_District));
    // The two hand-painted maps have collision-aligned platforms. Extend their
    // perimeter with dark architectural ribs. Free scenery can fill the lens.
    float2 outside=max(abs(v.uv-.5)-.5,0.)*float2(1672,941);
    float border=max(outside.x,outside.y);
    // Only sample the clear centre of the backdrop beyond a painted side.
    // Reflecting the painted image would invent a second exit and phantom ladders.
    float2 painted=saturate(v.uv);
    if(outside.x>0.){
      float side=step(.5,v.uv.x);
      // Sample the unobstructed skyline below the sun and above the catwalk.
      painted.x=.447+.049*sin((outside.x-62.)*.010+side*2.65+_Motion*_Shift*3.);
      painted.y=lerp(.402+.267*painted.y,.348+.608*painted.y,_Heat);
    }
    float2 landscape=(v.uv-_Framing.xy)*_Framing.z*.985+.5;
    float2 sampleUV=lerp(painted,landscape,art);
    half3 c=tex2D(_MainTex,sampleUV+float2(_Shift*(.6+.4*v.uv.y),0)*art*_Motion).rgb;
    if(border>0. && art<.5){
      half3 trim=lerp(half3(.077,.235,.33),half3(.34,.17,.058),_Heat);
      if(outside.x>0.){
        float across=frac((outside.x+5.)/168.);
        float beam=1.-smoothstep(.157,.17,across);
        float bevel=1.-smoothstep(.009,.021,abs(across-.13));
        float flash=1.-smoothstep(.14,.16,abs(frac(p.y/367.-_Moment*.085*_Motion)-.5));
        float brace=1.-smoothstep(.03,.04,abs(frac(p.y/231.+across*.37)-.5));
        float dusk=smoothstep(.52,1.,v.uv.y);
        half3 sky=lerp(half3(.20,.19,.42),half3(.13,.25,.32),_Heat);
        c=lerp(c*.82,sky,dusk*.72);
        c=lerp(c,trim*.34+.024,max(beam,brace)*.93)+trim*bevel*(.62+1.9*flash);
      }else{
        half3 distanceTone=lerp(trim*.24,trim*.72+half3(.06,.03,.09),step(1.,v.uv.y));
        c=lerp(c,distanceTone,smoothstep(0.,95.,border));
        if(v.uv.y<0.) {
          float pipe=abs(frac((border+7.)/86.)-.5);
          float led=1.-smoothstep(.08,.1,abs(frac(p.x/211.)-.5));
          c+=trim*(1.-smoothstep(.022,.052,pipe))*(.36+.68*led);
        }
      }
    }
    float2 q2=(v.uv-.5)*float2(1.18,1);
    c*=1-.31*smoothstep(.26,.74,length(q2));
    c=lerp(c,dot(c,half3(.25,.6,.15)).xxx,.08);
    c*=half3(.91,.945,.99);
    half band=saturate(1-abs(v.uv.y-.17)*6.);
    c+=half3(.014,.038,.068)*band;
    if(art*_Motion>.5){
    float mist=sin(6*v.uv.x+_Moment*.35)*.025;
    c+=art*_Motion*half3(.018,.049,.068)*(1-smoothstep(.07,.41+mist,v.uv.y));
    float2 ship=p-float2(frac(_Moment*.034)*3600-960,139+sin(_Moment*.43)*13);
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
