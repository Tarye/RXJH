// RXJH 电路生长 v3：随机起点 + 3 个随机折角 + 焊点头（更细的线）
Shader "RXJH/FX/CircuitGrow"
{
    Properties
    {
        [HDR] _Color ("Color (HDR)", Color) = (0.2, 1.3, 1.8, 1)
        _Intensity ("Intensity", Range(0, 8)) = 2.6

        [Header(Layout)]
        [Range(3, 32)] _Columns ("Trace Columns", Float) = 14
        [Range(0.001, 0.03)] _LineWidth ("Line Width", Float) = 0.0035
        _Aspect ("Aspect Correction", Float) = 1.0
        _Seed ("Seed", Float) = 0

        [Header(Growth)]
        [Range(0.02, 1)] _SpeedMin ("Min Speed", Float) = 0.06
        [Range(0.02, 1)] _SpeedMax ("Max Speed", Float) = 0.30
        [Range(1, 4)] _PadSize ("Solder Pad Size", Float) = 2.6
        [Range(0, 2)] _PadBright ("Solder Pad Glow", Float) = 1.4

        [Header(Edge)]
        [Range(0, 0.5)] _EdgeFade ("Edge Fade", Float) = 0.0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off
        Lighting Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            fixed4 _Color;
            float _Intensity, _Columns, _LineWidth, _Aspect, _Seed;
            float _SpeedMin, _SpeedMax, _PadSize, _PadBright, _EdgeFade;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float hash21(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            float distToSeg(float2 p, float2 a, float2 b)
            {
                float2 pa = p - a;
                float2 ba = b - a;
                float t = saturate(dot(pa, ba) / max(dot(ba, ba), 1e-6));
                return length(pa - ba * t);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float cols = _Columns;
                float col = floor(uv.x * cols);
                float cx = (col + 0.5) / cols;
                float base = col + _Seed * 17.0;

                float h1 = hash21(float2(base, 1.0));
                float h2 = hash21(float2(base, 2.0));
                float h3 = hash21(float2(base, 3.0));
                float h4 = hash21(float2(base, 4.0));
                float h5 = hash21(float2(base, 5.0));
                float h6 = hash21(float2(base, 6.0));
                float h7 = hash21(float2(base, 7.0));
                float h8 = hash21(float2(base, 8.0));
                float h9 = hash21(float2(base, 9.0));

                // 随机起点
                float2 p0 = float2(cx + (h1 - 0.5) * (0.9 / cols), clamp(h2, 0.05, 0.95));

                // 主方向：完全随机（不再是"从底往上"）
                float dirY = (h3 < 0.5) ? -1.0 : 1.0;
                float dirX1 = (h4 < 0.5) ? -1.0 : 1.0;
                float dirX2 = (h5 < 0.5) ? -1.0 : 1.0;
                float dirX3 = (h6 < 0.5) ? -1.0 : 1.0;

                // 段长随机，范围更宽
                float L0 = 0.06 + h7 * 0.26;
                float LH1 = 0.015 + h8 * 0.06;
                float L1 = 0.05 + h9 * 0.22;

                float2 p1 = p0 + float2(0.0, dirY * L0);
                float2 p2 = p1 + float2(dirX1 * LH1, 0.0);
                float2 p3 = p2 + float2(0.0, dirY * (0.05 + h8 * 0.20));
                float2 p4 = p3 + float2(dirX2 * (0.015 + h9 * 0.05), 0.0);
                float2 p5 = p4 + float2(0.0, dirY * (0.04 + h7 * 0.16));
                float2 p6 = p5 + float2(dirX3 * (0.012 + h6 * 0.04), 0.0);

                // 限制范围
                p1 = clamp(p1, 0.002, 0.998);
                p2 = clamp(p2, 0.002, 0.998);
                p3 = clamp(p3, 0.002, 0.998);
                p4 = clamp(p4, 0.002, 0.998);
                p5 = clamp(p5, 0.002, 0.998);
                p6 = clamp(p6, 0.002, 0.998);

                float2 pts[7] = { p0, p1, p2, p3, p4, p5, p6 };
                float segLen[6];
                [unroll] for (int k = 0; k < 6; k++)
                    segLen[k] = distance(pts[k], pts[k + 1]);

                float total = 0;
                [unroll] for (int m = 0; m < 6; m++) total += segLen[m];

                float speed = lerp(_SpeedMin, _SpeedMax, hash21(float2(base, 11.0)));
                float phase = hash21(float2(base, 12.0));
                float prog = frac(_Time.y * speed + phase) * total;

                float2 scaledP = float2(uv.x * _Aspect, uv.y);
                float dMin = 1e6;
                float acc = 0;
                float2 headPt = p0;

                [unroll] for (int s = 0; s < 6; s++)
                {
                    float L = max(segLen[s], 1e-5);
                    float2 dir = (pts[s + 1] - pts[s]) / L;
                    float drawn = clamp(prog - acc, 0.0, L);
                    float2 a = pts[s];
                    float2 b = pts[s] + dir * drawn;

                    float2 aS = float2(a.x * _Aspect, a.y);
                    float2 bS = float2(b.x * _Aspect, b.y);
                    dMin = min(dMin, distToSeg(scaledP, aS, bS));

                    if (prog >= acc && prog <= acc + L)
                        headPt = a + dir * drawn;

                    acc += L;
                }

                float w = _LineWidth * 0.5;
                float lineM = 1.0 - smoothstep(w, w * 2.2, dMin);

                float2 headS = float2(headPt.x * _Aspect, headPt.y);
                float hd = distance(scaledP, headS);
                float padR = w * _PadSize;
                float padM = 1.0 - smoothstep(padR * 0.65, padR, hd);
                float padCore = 1.0 - smoothstep(padR * 0.22, padR * 0.45, hd);

                float v = lineM * 0.95 + padM * _PadBright + padCore * _PadBright * 0.9;

                float prog01 = prog / max(total, 1e-4);
                v *= 1.0 - smoothstep(0.85, 1.0, prog01) * 0.65;

                float2 e = min(uv, 1.0 - uv);
                v *= smoothstep(0.0, max(_EdgeFade, 0.001), e.x);

                fixed4 c = _Color * _Intensity * v;
                c.a = saturate(v);
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
    Fallback Off
}
