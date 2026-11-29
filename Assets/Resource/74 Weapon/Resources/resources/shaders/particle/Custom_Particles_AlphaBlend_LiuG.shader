Shader "Custom/Particles/AlphaBlend_LiuG"
{
  Properties
  {
    _TintColor ("Tint Color", Color) = (0.5,0.5,0.5,0.5)
    _MainTex ("Particle Texture", 2D) = "white" {}
    _Alpha ("Alpha", float) = 1
    _SpeedX ("SpeedX", float) = 0
    _SpeedY ("SpeedY", float) = 0
    _Liuguang ("Liuguang", 2D) = "black" {}
    _liuguang_Color ("liuguang_Color", Color) = (1,0.3931034,0,0.522)
    _liuguang_Intensity ("liuguang_Intensity", Range(0, 2)) = 1.32208
  }
  SubShader
  {
    Tags
    { 
      "IGNOREPROJECTOR" = "true"
      "QUEUE" = "Transparent"
      "RenderType" = "Transparent"
    }
    Pass // ind: 1, name: 
    {
      Tags
      { 
        "IGNOREPROJECTOR" = "true"
        "QUEUE" = "Transparent"
        "RenderType" = "Transparent"
      }
      ZWrite Off
      Cull Off
      Fog
      { 
        Mode  Off
      } 
      Blend SrcAlpha OneMinusSrcAlpha
      ColorMask RGB
      // m_ProgramMask = 6
      CGPROGRAM
      //#pragma target 4.0
      
      #pragma vertex vert
      #pragma fragment frag
      
      #include "UnityCG.cginc"
      
      
      #define CODE_BLOCK_VERTEX
      //uniform float4 _Time;
      //uniform float4x4 unity_ObjectToWorld;
      //uniform float4x4 unity_MatrixVP;
      uniform float4 _MainTex_ST;
      uniform float4 _TintColor;
      uniform float _SpeedX;
      uniform float _SpeedY;
      uniform float _Alpha;
      uniform float4 _Liuguang_ST;
      uniform float _liuguang_Intensity;
      uniform float4 _liuguang_Color;
      uniform sampler2D _MainTex;
      uniform sampler2D _Liuguang;
      struct appdata_t
      {
          float4 vertex :POSITION0;
          float4 color :COLOR0;
          float2 texcoord :TEXCOORD0;
      };
      
      struct OUT_Data_Vert
      {
          float4 color :COLOR0;
          float2 texcoord :TEXCOORD0;
          float2 texcoord1 :TEXCOORD1;
          float4 vertex :SV_POSITION;
      };
      
      struct v2f
      {
          float4 color :COLOR0;
          float2 texcoord :TEXCOORD0;
          float2 texcoord1 :TEXCOORD1;
      };
      
      struct OUT_Data_Frag
      {
          float4 color :SV_Target0;
      };
      
      float4 u_xlat0;
      float4 u_xlat16_0;
      float4 u_xlat1;
      OUT_Data_Vert vert(appdata_t in_v)
      {
          OUT_Data_Vert out_v;
          out_v.vertex = UnityObjectToClipPos(in_v.vertex);
          u_xlat16_0 = (in_v.color * _TintColor);
          out_v.color = (u_xlat16_0 + u_xlat16_0);
          u_xlat1.xy = TRANSFORM_TEX(in_v.texcoord.xy, _MainTex);
          out_v.texcoord.xy = u_xlat1.xy;
          u_xlat1.xy = ((_Time.xx * float2(_SpeedX, _SpeedY)) + u_xlat1.xy);
          out_v.texcoord1.xy = u_xlat1.xy;
          return out_v;
      }
      
      #define CODE_BLOCK_FRAGMENT
      float4 u_xlat0_d;
      float3 u_xlat16_0_d;
      float3 u_xlat10_0;
      float4 u_xlat16_1;
      float4 u_xlat10_1;
      OUT_Data_Frag frag(v2f in_f)
      {
          OUT_Data_Frag out_f;
          u_xlat0_d.xy = TRANSFORM_TEX(in_f.texcoord1.xy, _Liuguang);
          u_xlat10_0.xyz = tex2D(_Liuguang, u_xlat0_d.xy).xyz;
          u_xlat10_1 = tex2D(_MainTex, in_f.texcoord.xy);
          u_xlat16_1 = (u_xlat10_1 * in_f.color);
          u_xlat16_0_d.xyz = (u_xlat10_0.xyz * u_xlat16_1.www);
          u_xlat0_d.xyz = (u_xlat16_0_d.xyz * _liuguang_Color.xyz);
          u_xlat0_d.xyz = ((u_xlat0_d.xyz * float3(_liuguang_Intensity, _liuguang_Intensity, _liuguang_Intensity)) + u_xlat16_1.xyz);
          u_xlat0_d.w = (u_xlat16_1.w * _Alpha);
          out_f.color = u_xlat0_d;
          return out_f;
      }
      
      
      ENDCG
      
    } // end phase
  }
  FallBack Off
}
