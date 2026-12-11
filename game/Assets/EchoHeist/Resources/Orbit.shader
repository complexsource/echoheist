Shader "Reactor/Orbit"
{
    Properties { _Tint ("Sky tint", Color) = (0.08, 0.48, 0.7, 1) }
    SubShader
    {
        Tags { "Queue"="Background" }
        Pass
        {
            ZWrite Off Cull Off ZTest Always
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Tint;
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.position = float4(v.vertex.xy, .5, 1);
                o.uv = v.vertex.xy * .5 + .5;
                #if UNITY_UV_STARTS_AT_TOP
                if (_ProjectionParams.x < 0) o.uv.y = 1.0 - o.uv.y;
                #endif
                return o;
            }
            float hash(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * float3(.1031, .1030, .0973));
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }
            float stars(float2 p)
            {
                float n = hash(floor(p));
                float2 star = frac(p) - .15 - .7 * float2(frac(83.3 * n), frac(19.8 * n));
                return saturate(1 - length(star) * 19) * step(.78, n) * n;
            }
            fixed4 frag(Varyings i) : SV_Target
            {
                float2 p = i.uv - .5;
                p.x *= _ScreenParams.x / _ScreenParams.y;
                float3 base = float3(.014, .025, .062);
                float3 nebula = _Tint.rgb * (.12 + .44 * saturate(1 - 2.7 * abs(p.y - .04 + p.x * .5)));
                float rim = length(p - float2(.26, -.41)) - .57;
                float glow = exp(-abs(rim) * 36);
                float3 sky = base + nebula * .48 + glow * _Tint.rgb * .5;
                sky += (stars(p * 18) * .45 + stars(p * 36) * .35) * float3(.66,.88,1);
                float haze = .52 + .21 * sin(138 * rim + p.x * 24) + .27 * sin(31 * rim + p.x * 9);
                float3 planet = base + _Tint.rgb * (glow * (.42 + haze * .17) + .12 * haze);
                sky = lerp(sky, planet, 1 - smoothstep(-.002, .002, rim));
                sky += float3(.23,.43,.5) * exp(-abs(rim) * 380);
                return fixed4(lerp(sky, base, smoothstep(.25,.52,abs(p.y)) * .8), 1);
            }
            ENDCG
        }
    }
}
