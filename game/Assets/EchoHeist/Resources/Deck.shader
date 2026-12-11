Shader "Reactor/Deck"
{
    SubShader
    {
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _PlateA, _PlateB, _Gate, _Core, _Pilot, _Sentry, _Sentry2;
            fixed4 _Sector;
            half _IsOpen;
            struct Varyings { float4 position : SV_POSITION; fixed4 color : COLOR; float3 world : TEXCOORD0; };
            Varyings vert(appdata_full input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.color = input.color;
                output.world = mul(unity_ObjectToWorld, input.vertex).xyz;
                return output;
            }
            half spot(float2 delta, float radius)
            {
                delta /= radius;
                half light = saturate(1 - dot(delta, delta));
                return light * light * light;
            }
            fixed4 frag(Varyings input) : SV_Target
            {
                float2 p = float2(input.world.x, -input.world.z / 1.24);
                half3 color = input.color.rgb;
                if (input.world.y < 1 && input.world.y > -4)
                {
                    float2 gate = p - _Gate.xy;
                    half3 reflection = half3(.03,.51,.65) * spot(p - _PlateA.xy,68);
                    reflection += half3(.38,.12,.68) * spot(p - _PlateB.xy,68);
                    reflection += half3(.30,.69,.26) * spot(p - _Core.xy,64);
                    reflection += half3(.6,.26,.03) * spot(p - _Pilot.xy,50);
                    reflection += half3(.51,.035,.068) * (spot(p - _Sentry.xy,45) + spot(p - _Sentry2.xy,45));
                    reflection += lerp(half3(.62,.05,.12),half3(.15,.64,.28),_IsOpen) * spot(gate * float2(.65,1.1),56);
                    half edge = saturate((abs(p.x - 195) - 102) / 65);
                    half rim = edge * (.6 + .4 * cos((p.y - 175)*.1122));
                    color *= (.82 + .11 * sin(p.y*.025 + p.x*.017) - .20 * edge);
                    color += reflection * .44 + _Sector.rgb * rim * .18;
                }
                return fixed4(color, 1);
            }
            ENDCG
        }
    }
}
