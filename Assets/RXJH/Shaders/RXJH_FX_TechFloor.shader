// RXJH 科技地板：残缺流动网格
// 每根线有独立的"完成度"，沿线按块切除，缺口位置各不相同
Shader "RXJH/FX/TechFloor"
{
    Properties
    {
        [HDR] _Color ("Color (HDR)", Color) = (0.2, 1.2, 1.8, 1)
        _Intensity ("Intensity", Range(0, 8)) = 2.2
        _Tiling ("Grid Cells", Range(2, 64)) = 20
        _LineWidth ("Line Width", Range(0.002, 0.1)) = 0.012

        _FlowX ("Flow Speed X", Float) = 0.25
        _FlowY ("Flow Speed Y", Float) = 0.15

        [Header(Broken)]
        [Range(0,1)] _CompletenessMin ("Min Completeness", Float) = 0.15
        [Range(0,1)] _FullLineChance ("Full Line Chance", Float) = 0.05
        [Range(1,5)] _CompletenessBias ("Broken Bias (higher = more broken)", Float) = 2.5
        [Range(0.5,8)] _BlockLen ("Block Length (cells)", Float) = 2.0

        [Header(Edge)]
        [Range(0.2,0.95)] _EdgeStart ("Edge Fade Start", Float) = 0.45
        [Range(2,10)] _CornerRound ("Corner Roundness", Float) = 4.0
        [Range(0,1)] _DensityFalloff ("Edge Density Falloff", Float) = 0.8

        [Range(0,1)] _PulseAmount ("Pulse Amount", Float) = 0.08
        _PulseSpeed ("Pulse Speed", Float) = 1.6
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
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float2 objXY : TEXCOORD0; };

            fixed4 _Color;
            float _Intensity, _Tiling, _LineWidth;
            float _FlowX, _FlowY;
            float _CompletenessMin, _FullLineChance, _CompletenessBias, _BlockLen;
            float _EdgeStart, _CornerRound, _DensityFalloff;
            float _PulseAmount, _PulseSpeed;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.objXY = v.vertex.xy;
                return o;
            }

            float hash21(float2 p)
            {
                return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 g = i.objXY * _Tiling + float2(_FlowX, _FlowY) * _Time.y;
                float2 f = frac(g);

                float w = max(fwidth(f.x), 0.0005);

                float edgeX = min(f.x, 1.0 - f.x);
                float edgeY = min(f.y, 1.0 - f.y);
                float maskV = 1.0 - smoothstep(_LineWidth, _LineWidth + w * 2.0, edgeX);
                float maskH = 1.0 - smoothstep(_LineWidth, _LineWidth + w * 2.0, edgeY);

                float idxX = round(g.x);
                float idxY = round(g.y);

                // 每条线的完成度：0.35 ~ 1.0，部分线直接给 1（完整）
                float compV = _CompletenessMin + (1.0 - _CompletenessMin) * pow(hash21(float2(idxX, 7.7)), _CompletenessBias);
                float compH = _CompletenessMin + (1.0 - _CompletenessMin) * pow(hash21(float2(idxY + 51.0, 7.7)), _CompletenessBias);

                compV = max(compV, step(1.0 - _FullLineChance, hash21(float2(idxX, 21.1))));
                compH = max(compH, step(1.0 - _FullLineChance, hash21(float2(idxY + 71.0, 21.1))));

                // 沿线分块：每块独立决定是否存在，缺口位置天然不同
                float blockV = floor(g.y / _BlockLen);
                float blockH = floor(g.x / _BlockLen);

                float visV = step(1.0 - compV, hash21(float2(idxX, blockV + 3.0)));
                float visH = step(1.0 - compH, hash21(float2(idxY + 17.0, blockH + 3.0)));

                maskV *= visV;
                maskH *= visH;

                float v = max(maskV, maskH);

                // 圆角方形距离
                float2 q = abs(i.objXY) * 2.0;
                float dist = pow(pow(q.x, _CornerRound) + pow(q.y, _CornerRound), 1.0 / _CornerRound);

                float edgeMask = 1.0 - smoothstep(_EdgeStart, 1.0, dist);
                float densityMask = 1.0 - smoothstep(0.35, 1.0, dist) * _DensityFalloff;

                v *= edgeMask * densityMask;
                v *= 1.0 + sin(_Time.y * _PulseSpeed) * _PulseAmount;

                fixed4 col = _Color * _Intensity * v;
                col.a = saturate(v);
                col.rgb *= col.a;
                return col;
            }
            ENDCG
        }
    }
    Fallback Off
}
