// RXJH 能量刃：半透明本体 + 菲涅尔亮边 + 流动扫描线
Shader "RXJH/Weapon/EnergyBlade"
{
    Properties
    {
        [Header(Body)]
        _MainTex ("Base Texture", 2D) = "white" {}
        [HDR] _Color ("Body Color (HDR)", Color) = (0.15, 0.7, 1.0, 1)
        _Alpha ("Body Alpha", Range(0, 1)) = 0.30
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        [Enum(Off,0,On,1)] _ZWrite ("ZWrite", Float) = 0

        [Header(Rim)]
        [HDR] _RimColor ("Rim Color (HDR)", Color) = (0.4, 1.7, 2.4, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 2.2
        _RimStrength ("Rim Strength", Range(0, 4)) = 1.6

        [Header(Scan)]
        [HDR] _ScanColor ("Scan Color (HDR)", Color) = (0.6, 2.0, 2.6, 1)
        _ScanSpeed ("Scan Speed", Float) = 0.6
        _ScanDensity ("Scan Density", Float) = 3.0
        _ScanWidth ("Scan Width", Range(0.01, 0.5)) = 0.12
        _ScanStrength ("Scan Strength", Range(0, 2)) = 0.8
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite [_ZWrite]
        Cull [_Cull]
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
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float3 worldViewDir : TEXCOORD2;
                float3 objPos : TEXCOORD3;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color, _RimColor, _ScanColor;
            float _Alpha, _RimPower, _RimStrength;
            float _ScanSpeed, _ScanDensity, _ScanWidth, _ScanStrength;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldViewDir = normalize(WorldSpaceViewDir(v.vertex));
                o.objPos = v.vertex.xyz;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.uv);

                // 本体：半透明
                fixed3 body = tex.rgb * _Color.rgb;
                float alpha = _Alpha;

                // 菲涅尔亮边：视线越偏边缘越亮
                float nDotV = saturate(dot(normalize(i.worldNormal), normalize(i.worldViewDir)));
                float fres = pow(1.0 - nDotV, _RimPower);
                float3 rim = _RimColor.rgb * fres * _RimStrength;

                // 扫描线：沿物体 Y 轴流动
                float band = frac(i.objPos.y * _ScanDensity - _Time.y * _ScanSpeed);
                float scan = smoothstep(1.0 - _ScanWidth, 1.0, band) * _ScanStrength;
                float3 scanCol = _ScanColor.rgb * scan;

                float3 finalCol = body + rim + scanCol;
                float finalA = saturate(alpha + fres * 0.85 + scan * 0.5);

                return fixed4(finalCol * finalA, finalA);
            }
            ENDCG
        }
    }
    Fallback Off
}
