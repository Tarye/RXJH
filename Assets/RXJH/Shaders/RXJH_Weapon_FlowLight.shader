// RXJH 武器流光着色器（内置管线，无需任何脚本）
// 原理：武器原贴图打底，再叠加一层按 _Time 自动滚动的流光贴图
// 用法：新建材质 -> Shader 选 RXJH/Weapon/FlowLight -> 填贴图 -> 拖到武器上
Shader "RXJH/Weapon/FlowLight"
{
    Properties
    {
        [Header(Base)]
        _MainTex ("武器贴图", 2D) = "white" {}
        _BaseColor ("武器色调", Color) = (1,1,1,1)
        _Glossiness ("光滑度", Range(0,1)) = 0.2

        [Header(Flow)]
        _FlowTex ("流光贴图（黑白）", 2D) = "black" {}
        [HDR] _FlowColor ("流光颜色(HDR)", Color) = (0.2, 0.9, 1, 1)
        _FlowTiling ("流光平铺 XY", Vector) = (2, 1, 0, 0)
        _FlowSpeed ("流速 XY", Vector) = (0.35, 0, 0, 0)
        _FlowStrength ("流光强度", Range(0, 10)) = 2.5
        _RimPower ("边缘锐度", Range(0.5, 8)) = 2.5
        _RimStrength ("边缘增强", Range(0, 3)) = 0.9
        _FlowContrast ("流光对比度", Range(0.5, 4)) = 1.4
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 200

        Pass
        {
            Tags { "LightMode"="ForwardBase" }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _BaseColor;
            float _Glossiness;

            sampler2D _FlowTex;
            float4 _FlowTex_ST;
            fixed4 _FlowColor;
            float4 _FlowTiling;
            float4 _FlowSpeed;
            float _FlowStrength;
            float _RimPower;
            float _RimStrength;
            float _FlowContrast;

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
                float3 worldPos : TEXCOORD2;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // 1. 武器底色
                fixed3 baseCol = tex2D(_MainTex, i.uv).rgb * _BaseColor.rgb;

                float3 n = normalize(i.worldNormal);
                float3 l = normalize(_WorldSpaceLightPos0.xyz);
                float3 viewDir = normalize(UnityWorldSpaceViewDir(i.worldPos));

                // 半兰伯特，避免背光死黑
                float ndl = saturate(dot(n, l) * 0.5 + 0.5);
                fixed3 ambient = UNITY_LIGHTMODEL_AMBIENT.rgb;
                fixed3 lit = baseCol * (ambient + _LightColor0.rgb * ndl);

                // 高光（简易）
                float3 h = normalize(l + viewDir);
                float spec = pow(saturate(dot(n, h)), 32) * _Glossiness;
                lit += _LightColor0.rgb * spec;

                // 2. 流光：UV 随时间滚动
                float2 flowUV = i.uv * _FlowTiling.xy + _Time.y * _FlowSpeed.xy;
                float flow = tex2D(_FlowTex, flowUV).r;
                flow = pow(saturate(flow), _FlowContrast);

                // 3. 边缘增强，让流光贴着轮廓走
                float rim = pow(1.0 - saturate(dot(n, viewDir)), _RimPower);

                fixed3 emission = _FlowColor.rgb * flow * _FlowStrength * (0.35 + rim * _RimStrength);

                return fixed4(lit + emission, 1);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
