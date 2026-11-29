Shader "Xffect/mask_blend"
{
  Properties
  {
    _TintColor ("Tint Color", Color) = (0.5,0.5,0.5,0.5)
    _MainTex ("Main Texture", 2D) = "white" {}
    _MaskTex ("Mask Texture (RG)", 2D) = "white" {}
    _ScrollTimeX ("Scroll X Factor", float) = 0
    _ScrollTimeY ("Scroll Y Factor", float) = 0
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
      Blend SrcAlpha One
      // m_ProgramMask = 6
      CGPROGRAM
      //#pragma target 4.0
      
      #pragma vertex vert
      #pragma fragment frag
      
      #include "UnityCG.cginc"
      
      
      #define CODE_BLOCK_VERTEX
      //uniform float4x4 unity_ObjectToWorld;
      //uniform float4x4 unity_MatrixVP;
      //uniform float4 _Time;
      uniform float _ScrollTimeX;
      uniform float _ScrollTimeY;
      uniform float4 _TintColor;
      uniform sampler2D _MaskTex;
      uniform sampler2D _MainTex;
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
          float4 vertex :SV_POSITION;
      };
      
      struct v2f
      {
          float4 color :COLOR0;
          float2 texcoord :TEXCOORD0;
      };
      
      struct OUT_Data_Frag
      {
          float4 color :SV_Target0;
      };
      
      float4 u_xlat0;
      float4 u_xlat1;
      OUT_Data_Vert vert(appdata_t in_v)
      {
          OUT_Data_Vert out_v;
          out_v.vertex = UnityObjectToClipPos(in_v.vertex);
          out_v.color = in_v.color;
          out_v.texcoord.xy = in_v.texcoord.xy;
          return out_v;
      }
      
      #define CODE_BLOCK_FRAGMENT
      float2 u_xlat0_d;
      float4 u_xlat16_0;
      float3 u_xlat10_0;
      float u_xlat16_1;
      float4 u_xlat10_2;
      OUT_Data_Frag frag(v2f in_f)
      {
          OUT_Data_Frag out_f;
          u_xlat0_d.x = frac(_Time.y);
          u_xlat0_d.xy = ((u_xlat0_d.xx * float2(_ScrollTimeX, _ScrollTimeY)) + in_f.texcoord.xy);
          u_xlat10_0.xyz = tex2D(_MaskTex, u_xlat0_d.xy).xyz;
          u_xlat16_1 = dot(u_xlat10_0.xyz, float3(0.219999999, 0.707000017, 0.0710000023));
          u_xlat16_0 = (in_f.color + in_f.color);
          u_xlat16_0 = (u_xlat16_0 * _TintColor);
          u_xlat10_2 = tex2D(_MainTex, in_f.texcoord.xy);
          u_xlat16_0 = (u_xlat16_0 * u_xlat10_2);
          u_xlat16_0 = (float4(u_xlat16_1, u_xlat16_1, u_xlat16_1, u_xlat16_1) * u_xlat16_0);
          out_f.color = u_xlat16_0;
          return out_f;
      }
      
      
      ENDCG
      
    } // end phase
  }
  FallBack Off
}
