// RXJH 自研粒子着色器（内置管线）
// 特点：HDR 染色、UV 流动、可选软粒子、可在 Additive / AlphaBlend 之间切换
// 完全原创，不依赖任何第三方包
Shader "RXJH/FX/Particle"
{
    Properties
    {
        [HDR] _Color ("Tint (HDR)", Color) = (1,1,1,1)
        _MainTex ("Texture", 2D) = "white" {}
        _Intensity ("Intensity", Range(0, 8)) = 1.5
        _ScrollX ("UV Scroll X", Float) = 0
        _ScrollY ("UV Scroll Y", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 10
        [Enum(Off,0,On,1)] _ZWrite ("ZWrite", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
        [Toggle] _SoftParticles ("Soft Particles", Float) = 0
        _SoftDistance ("Soft Distance", Range(0.01, 3)) = 0.4
        _Cutoff ("Alpha Cutoff", Range(0, 0.5)) = 0.001
        [Toggle] _EdgeFade ("Edge Fade (V)", Float) = 0
        _EdgeWidth ("Edge Width", Range(0.01, 0.5)) = 0.35
        _EdgePower ("Edge Power", Range(0.5, 4)) = 1.5
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Blend [_SrcBlend] [_DstBlend]
        ZWrite [_ZWrite]
        Cull [_Cull]
        Lighting Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ SOFTPARTICLES_ON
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
                float4 projPos : TEXCOORD1;
                float eyeDepth : TEXCOORD2;
                float2 uvRaw : TEXCOORD3;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _Intensity;
            float _ScrollX;
            float _ScrollY;
            float _SoftDistance;
            float _Cutoff;
            float _EdgeFade;
            float _EdgeWidth;
            float _EdgePower;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uvRaw = TRANSFORM_TEX(v.uv, _MainTex);
                o.uv = o.uvRaw + float2(_ScrollX, _ScrollY) * _Time.y;
                o.color = v.color * _Color;
                o.projPos = ComputeScreenPos(o.pos);
                o.eyeDepth = -mul(UNITY_MATRIX_MV, v.vertex).z;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.uv);
                fixed4 col = tex * i.color * _Intensity;

                float soft = 1.0;
                #ifdef SOFTPARTICLES_ON
                    float sceneDepth = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.projPos)));
                    soft = saturate((sceneDepth - i.eyeDepth) / max(_SoftDistance, 0.001));
                #endif

                if (_EdgeFade > 0.5)
                {
                    float vf = saturate(min(i.uvRaw.y, 1.0 - i.uvRaw.y) / max(_EdgeWidth, 0.001));
                    col.a *= pow(vf, _EdgePower);
                }

                col.a *= soft;
                clip(col.a - _Cutoff);
                col.rgb *= col.a;
                return col;
            }
            ENDCG
        }
    }
    Fallback Off
}
