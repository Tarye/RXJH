// RXJH 弧线环：可调弧段长度与起始角度，用极坐标裁剪实现
Shader "RXJH/FX/ArcRing"
{
    Properties
    {
        [HDR] _Color ("Tint (HDR)", Color) = (0.2, 1.4, 1.9, 1)
        _MainTex ("Ring Texture", 2D) = "white" {}
        _Intensity ("Intensity", Range(0, 8)) = 2
        _ArcStart ("Arc Start (0-1)", Range(0, 1)) = 0
        _ArcLength ("Arc Length (0-1)", Range(0.02, 1)) = 0.5
        _Softness ("Edge Softness", Range(0.001, 0.2)) = 0.03
        _Radius ("Ring Radius (0-0.5)", Range(0, 0.5)) = 0.35
        _Thickness ("Ring Thickness (0-0.5)", Range(0.001, 0.5)) = 0.5
        _RadialSoftness ("Radial Softness", Range(0.001, 0.2)) = 0.02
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

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _Intensity;
            float _ArcStart;
            float _ArcLength;
            float _Softness;
            float _Radius;
            float _Thickness;
            float _RadialSoftness;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.uv);
                fixed4 col = tex * i.color * _Intensity;

                // 极坐标裁剪：只保留 [ArcStart, ArcStart + ArcLength] 的弧段
                float2 d = i.uv - 0.5;
                float ang = atan2(d.y, d.x) / 6.2831853 + 0.5;
                float rel = frac(ang - _ArcStart + 1.0);

                float a = smoothstep(0.0, _Softness, rel)
                        * smoothstep(0.0, _Softness, _ArcLength - rel);

                // 径向裁剪：只保留半径 [_Radius - _Thickness, _Radius + _Thickness] 的环带
                // _Thickness = 0.5 时覆盖整个圆盘（保持旧的实心扇形效果）
                float r = length(d);
                float inner = _Radius - _Thickness;
                float outer = _Radius + _Thickness;
                float band = smoothstep(inner - _RadialSoftness, inner + _RadialSoftness, r)
                           * (1.0 - smoothstep(outer - _RadialSoftness, outer + _RadialSoftness, r));
                a *= band;

                col.a *= a;
                col.rgb *= col.a;
                return col;
            }
            ENDCG
        }
    }
    Fallback Off
}
