Shader "Runner/Stage"
{
 Properties { _Sky ("Ascent",2D)="white"{} _MainTex ("Paint", 2D)="white"{} }
 SubShader {
  Tags { "Queue"="Geometry" }
  Pass {
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex,_Sky;
   float4 _Eye, _Grade;
   float _Summit,_VariantSky,_Invert;
   float _Heat, _Moment, _Unlocked;
   float4 _Gate, _Framing;
   float _District,_Motion,_Shift;
   struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
   V vert(appdata_base v){ V o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.texcoord.xy; return o; }
   fixed4 frag(V v):SV_Target{
    float2 p=float2(v.uv.x,1-v.uv.y)*float2(1672,941);
    if(_District>=4.5){
      // Four paintings in one atlas. Clamp within each half, including when
      // inspecting the full route or on tablet and ultrawide viewports.
      float n=_District-5;
      float2 uv=(p-_Eye.xy)/max(float2(1,1),_Eye.zw);
      float aspect=_Eye.z/max(1.,_Eye.w);
      uv*=float2(min(1.,aspect*.5625),min(1.,1.77778/aspect));
      uv.y=-uv.y;
      uv=uv*.87+.5+float2((_Eye.x-836.)*.000038+_Shift,_Eye.y*-.000009);
      float t=_Moment*_Motion;
      if(n<.5){
        uv.x+=sin(uv.y*27+t*1.9)*.0028*_Motion;
        uv.y+=cos(uv.x*23+t*1.4)*.0021*_Motion;
      }
      float2 offset=float2(frac(n*.5),.5-.5*step(1.5,n));
      half3 paint=tex2D(_MainTex,offset+clamp(uv,.012,.988)*.5).rgb;
      float rim=smoothstep(.18,.66,length(uv-.5));
      paint*=lerp(.72,.42,rim)*(.65+.4*_Grade.rgb);
      if(n<.5){
        // Let the distant domes recede behind the luminous robot silhouettes.
        float depth=saturate(1.-uv.y);
        paint=paint*half3(.68,.78,.92)+half3(.007,.026,.058)*depth;
        float shaft=sin(uv.x*37+uv.y*7+t*.5)+sin(uv.x*53+uv.y*13-t*.6);
        paint+=half3(.021,.10,.12)*max(0.,shaft)*uv.y;
        float2 ripples=uv*float2(43.,94.);
        float lace=sin(ripples.x+t*.68+sin(ripples.y*.43-t*.5))+cos(ripples.y+shaft*1.55-t);
        paint+=half3(.045,.136,.14)*smoothstep(1.40,1.97,lace)*smoothstep(.62,.96,uv.y);
      }else if(n<1.5){
        paint+=half3(.14,.039,.011)*pow(saturate(1.-uv.y),3.)*(1.+.26*sin(t*3+p.x*.012));
      }else if(n<2.5){
        paint=lerp(paint,half3(.15,.23,.39),.19+.12*sin(uv.y*7+t*.45));
      }else{
        paint=lerp(paint,paint.bgr*half3(.97,.74,1.52),_Invert*.74);
      }
      return fixed4(paint+half3(.012,.022,.055),1.);
    }
    float art=step(.5,_District)*(1-step(1.5,_District)+step(2.5,_District));
    half3 c=0;
    if(p.y> -27.){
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
    c=tex2D(_MainTex,sampleUV+float2(_Shift*(.6+.4*v.uv.y),0)*art*_Motion).rgb;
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
        // Continue the painted deck into a soft shadow behind the controls.
        // Repeated horizontal details here read as screen artifacts during camera motion.
        half3 shadow=lerp(trim*.36,half3(.016,.03,.063),smoothstep(30.,230.,border));
        half3 distanceTone=lerp(shadow,trim*.72+half3(.06,.03,.09),step(1.,v.uv.y));
        c=lerp(c,distanceTone,smoothstep(0.,116.,border));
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
    }
    if(p.y<72.){
      // Keep the original painted decks in world space and crossfade above
      // their horizon. Parallax only moves the distant skyline.
      float2 st=float2(.5+(p.x-836.-(_Eye.x-836.)*.34)/1990.,
          .175+(-p.y*.66-_Eye.y*.34)/max(1310.,-_Summit*1.29));
      half3 sky=tex2D(_Sky,clamp(st,.002,.998)).rgb;
      half3 tint=_District==2?half3(1.53,.79,.54):_District==3?half3(.69,1.15,1.21):_District==4?half3(1.18,.69,1.08):half3(.82,.99,1.12);
      sky=sky*tint*.87;
      float lane=abs(frac((p.y+175.-_Eye.y*.18)/514.)-.5);
      float flyer=frac((p.x+_Moment*103.*_Motion)/1860.);
      sky+=half3(.21,.63,.95)*saturate(1.-lane*107.)*smoothstep(.907,.998,flyer)*_Motion;
      c=lerp(c,sky,1.-smoothstep(-27.,72.,p.y));
    }
    // The sky warms towards extraction. The grade affects scenery only,
    // leaving gameplay colors and the safe/danger states independent.
    half rise=saturate((72.-p.y)/max(260.,-_Summit));
    half3 grade=_Grade.rgb;
    half horizon=saturate(1.-abs(v.uv.x-.56)*1.55);
    c*=lerp(half3(.70,.70,.76)+grade*.30,half3(.76,.76,.82)+grade*.30,rise);
    c+=grade*(horizon*horizon)*(.021+rise*.080);
    // End caps stay at the physical walls, with any extra bleed under a cutout.
    float edge=max(-p.x,p.x-1672.);
    if(edge>-3.){
      half3 trim=half3(.055,.099,.17);
      float led=smoothstep(.38,.48,abs(frac((p.y+42.)/207.)-.5));
      c=lerp(c,trim,.83);
      c+=half3(.15,.58,.66)*saturate(1.-abs(edge-3.)*.23)*(.4+.5*led);
      c+=half3(.13,.21,.27)*saturate(1.-abs(edge-18.)*.1);
    }
    return fixed4(c,1);
   }
   ENDCG
  }
 }
}
