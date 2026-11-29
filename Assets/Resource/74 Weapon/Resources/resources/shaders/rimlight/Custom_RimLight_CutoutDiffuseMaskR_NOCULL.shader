Shader "Custom/RimLight/CutoutDiffuseMaskR_NOCULL"
{
  Properties
  {
    _MainColor ("Main Color", Color) = (0.56,0.56,0.56,0.56)
    _MainTex ("Base (RGB) Trans (A)", 2D) = "white" {}
    _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
    _RimColor ("Rim Color", Color) = (0.353,0.353,0.353,0)
    _LightArgs ("x:MainColor Scale y:Light Scale z:DiffuseLightCoff w: Rim Power", Vector) = (1,0.21,1,3)
    _UIRimMask ("UI Rim Mask", Vector) = (1,1,0,0)
    _FlowColor ("Flow Color", Color) = (1,1,1,0)
    _FlowTex ("FlowTex", 2D) = "black" {}
    _FlowDir ("x:U速度 y:V速度  z:流光亮度 ", Vector) = (1,1,1,0)
  }
  SubShader
  {
    Tags
    { 
      "IGNOREPROJECTOR" = "true"
      "QUEUE" = "AlphaTest"
      "RenderType" = "TransparentCutout"
    }
    LOD 100
    Pass // ind: 1, name: Basic
    {
      Name "Basic"
      Tags
      { 
        "IGNOREPROJECTOR" = "true"
        "QUEUE" = "AlphaTest"
        "RenderType" = "TransparentCutout"
      }
      LOD 100
      Cull Off
      Lighting On
      // m_ProgramMask = 6
      CGPROGRAM
      //#pragma target 4.0
      
      #pragma vertex vert
      #pragma fragment frag
      
      #include "UnityCG.cginc"
      #define conv_mxt4x4_0(mat4x4) float4(mat4x4[0].x,mat4x4[1].x,mat4x4[2].x,mat4x4[3].x)
      #define conv_mxt4x4_1(mat4x4) float4(mat4x4[0].y,mat4x4[1].y,mat4x4[2].y,mat4x4[3].y)
      #define conv_mxt4x4_2(mat4x4) float4(mat4x4[0].z,mat4x4[1].z,mat4x4[2].z,mat4x4[3].z)
      #define conv_mxt4x4_3(mat4x4) float4(mat4x4[0].w,mat4x4[1].w,mat4x4[2].w,mat4x4[3].w)
      
      
      #define CODE_BLOCK_VERTEX
      //uniform float3 _WorldSpaceCameraPos;
      //uniform float4 _WorldSpaceLightPos0;
      //uniform float4x4 unity_ObjectToWorld;
      //uniform float4x4 unity_MatrixVP;
      uniform float4 _LightArgs;
      uniform float4 _LightColor0;
      uniform float4 _UIRimMask;
      uniform float4 _MainColor;
      //uniform float4 _Time;
      uniform float _Cutoff;
      uniform float4 _FlowTex_ST;
      uniform float4 _FlowColor;
      uniform float4 _FlowDir;
      uniform float4 _RimColor;
      uniform sampler2D _MainTex;
      uniform sampler2D _FlowTex;
      struct appdata_t
      {
          float4 vertex :POSITION0;
          float3 normal :NORMAL0;
          float2 texcoord :TEXCOORD0;
      };
      
      struct OUT_Data_Vert
      {
          float3 vs_NORMAL0 :NORMAL0;
          float2 texcoord :TEXCOORD0;
          float3 texcoord2 :TEXCOORD2;
          float3 texcoord3 :TEXCOORD3;
          float4 vertex :SV_POSITION;
      };
      
      struct v2f
      {
          float3 vs_NORMAL0 :NORMAL0;
          float2 texcoord :TEXCOORD0;
          float3 texcoord2 :TEXCOORD2;
          float3 texcoord3 :TEXCOORD3;
      };
      
      struct OUT_Data_Frag
      {
          float4 color :SV_Target0;
      };
      
      float4 u_xlat0;
      float4 u_xlat1;
      float4 u_xlat2;
      float3 u_xlat16_3;
      float u_xlat12;
      float u_xlat16_15;
      OUT_Data_Vert vert(appdata_t in_v)
      {
          OUT_Data_Vert out_v;
          u_xlat0 = (in_v.vertex.yyyy * conv_mxt4x4_1(unity_ObjectToWorld));
          u_xlat0 = ((conv_mxt4x4_0(unity_ObjectToWorld) * in_v.vertex.xxxx) + u_xlat0);
          u_xlat0 = ((conv_mxt4x4_2(unity_ObjectToWorld) * in_v.vertex.zzzz) + u_xlat0);
          u_xlat1 = (u_xlat0 + conv_mxt4x4_3(unity_ObjectToWorld));
          u_xlat0.xyz = ((conv_mxt4x4_3(unity_ObjectToWorld).xyz * in_v.vertex.www) + u_xlat0.xyz);
          u_xlat0.xyz = ((-u_xlat0.xyz) + _WorldSpaceCameraPos.xyz);
          out_v.vertex = mul(unity_MatrixVP, u_xlat1);
          u_xlat1.xyz = (in_v.normal.yyy * conv_mxt4x4_1(unity_ObjectToWorld).xyz);
          u_xlat1.xyz = ((conv_mxt4x4_0(unity_ObjectToWorld).xyz * in_v.normal.xxx) + u_xlat1.xyz);
          u_xlat1.xyz = ((conv_mxt4x4_2(unity_ObjectToWorld).xyz * in_v.normal.zzz) + u_xlat1.xyz);
          u_xlat1.xyz = normalize(u_xlat1.xyz);
          out_v.vs_NORMAL0.xyz = u_xlat1.xyz;
          u_xlat12 = dot(u_xlat1.xyz, _WorldSpaceLightPos0.xyz);
          u_xlat12 = max(u_xlat12, 0.00100000005);
          u_xlat1.xyz = (float3(u_xlat12, u_xlat12, u_xlat12) * _LightColor0.xyz);
          out_v.texcoord2.xyz = ((u_xlat1.xyz * _LightArgs.zzz) + _MainColor.xyz);
          out_v.texcoord.xy = in_v.texcoord.xy;
          u_xlat16_3.xy = (u_xlat0.xy * _UIRimMask.xy);
          u_xlat16_3.z = (u_xlat0.z + (-_UIRimMask.z));
          out_v.texcoord3.xyz = normalize(u_xlat16_3.xyz);
          return out_v;
      }
      
      #define CODE_BLOCK_FRAGMENT
      float2 u_xlat0_d;
      float4 u_xlat10_0;
      float3 u_xlat16_1;
      float4 u_xlat2_d;
      int u_xlatb2;
      float4 u_xlat3;
      float3 u_xlat16_3_d;
      OUT_Data_Frag frag(v2f in_f)
      {
          OUT_Data_Frag out_f;
          u_xlat10_0 = tex2D(_MainTex, in_f.texcoord.xy);
          u_xlat16_1.x = (u_xlat10_0.w + (-_Cutoff));
          u_xlatb2 = (u_xlat16_1.x<0);
          if(((int(u_xlatb2) * (-1))!=0))
          {
              discard;
          }
          u_xlat16_1.x = dot(in_f.texcoord3.xyz, in_f.vs_NORMAL0.xyz);
          u_xlat16_1.x = ((-abs(u_xlat16_1.x)) + 1);
          u_xlat16_1.x = log2(u_xlat16_1.x);
          u_xlat16_1.x = (u_xlat16_1.x * _LightArgs.w);
          u_xlat16_1.x = exp2(u_xlat16_1.x);
          u_xlat16_1.xyz = (u_xlat16_1.xxx * _RimColor.xyz);
          u_xlat16_1.xyz = clamp(u_xlat16_1.xyz, 0, 1);
          u_xlat16_3_d.xyz = ((_LightArgs.yyy * in_f.texcoord2.xyz) + _LightArgs.xxx);
          u_xlat16_1.xyz = ((u_xlat10_0.xyz * u_xlat16_3_d.xyz) + u_xlat16_1.xyz);
          u_xlat0_d.xy = TRANSFORM_TEX(in_f.texcoord.xy, _FlowTex);
          u_xlat0_d.xy = ((_Time.xx * _FlowDir.xy) + u_xlat0_d.xy);
          u_xlat2_d.yz = tex2D(_FlowTex, u_xlat0_d.xy).yz;
          u_xlat2_d.x = float(0);
          u_xlat2_d.w = float(1);
          u_xlat3.xyz = ((_FlowColor.xyz * u_xlat2_d.yyy) + (-u_xlat2_d.xyz));
          u_xlat3.w = 0;
          u_xlat2_d = ((_FlowColor.xxxx * u_xlat3) + u_xlat2_d);
          u_xlat10_0.x = tex2D(_FlowTex, in_f.texcoord.xy).x;
          u_xlat2_d = (u_xlat2_d * u_xlat10_0.xxxx);
          out_f.color.xyz = ((u_xlat2_d.xyz * _FlowDir.zzz) + u_xlat16_1.xyz);
          out_f.color.w = ((u_xlat2_d.w * _FlowDir.z) + u_xlat10_0.w);
          return out_f;
      }
      
      
      ENDCG
      
    } // end phase
    Pass // ind: 2, name: ShadowCaster
    {
      Name "ShadowCaster"
      Tags
      { 
        "IGNOREPROJECTOR" = "true"
        "LIGHTMODE" = "SHADOWCASTER"
        "QUEUE" = "AlphaTest"
        "RenderType" = "TransparentCutout"
        "SHADOWSUPPORT" = "true"
      }
      LOD 100
      Cull Off
      Offset 1, 1
      Fog
      { 
        Mode  Off
      } 
      // m_ProgramMask = 6
      CGPROGRAM
      #pragma multi_compile SHADOWS_DEPTH
      //#pragma target 4.0
      
      #pragma vertex vert
      #pragma fragment frag
      
      #include "UnityCG.cginc"
      
      
      #define CODE_BLOCK_VERTEX
      //uniform float4 unity_LightShadowBias;
      //uniform float4x4 unity_ObjectToWorld;
      //uniform float4x4 unity_MatrixVP;
      uniform float _Cutoff;
      uniform sampler2D _Mask;
      struct appdata_t
      {
          float4 vertex :POSITION0;
          float2 texcoord :TEXCOORD0;
      };
      
      struct OUT_Data_Vert
      {
          float2 texcoord1 :TEXCOORD1;
          float4 vertex :SV_POSITION;
      };
      
      struct v2f
      {
          float2 texcoord1 :TEXCOORD1;
      };
      
      struct OUT_Data_Frag
      {
          float4 color :SV_Target0;
      };
      
      float4 u_xlat0;
      float4 u_xlat1;
      float u_xlat4;
      OUT_Data_Vert vert(appdata_t in_v)
      {
          OUT_Data_Vert out_v;
          u_xlat0 = UnityObjectToClipPos(in_v.vertex);
          u_xlat1.x = (unity_LightShadowBias.x / u_xlat0.w);
          u_xlat1.x = clamp(u_xlat1.x, 0, 1);
          u_xlat4 = (u_xlat0.z + u_xlat1.x);
          u_xlat1.x = max((-u_xlat0.w), u_xlat4);
          out_v.vertex.xyw = u_xlat0.xyw;
          u_xlat0.x = ((-u_xlat4) + u_xlat1.x);
          out_v.vertex.z = ((unity_LightShadowBias.y * u_xlat0.x) + u_xlat4);
          out_v.texcoord1.xy = in_v.texcoord.xy;
          return out_v;
      }
      
      #define CODE_BLOCK_FRAGMENT
      float u_xlat10_0;
      int u_xlatb0;
      float u_xlat16_1;
      OUT_Data_Frag frag(v2f in_f)
      {
          OUT_Data_Frag out_f;
          u_xlat10_0 = tex2D(_Mask, in_f.texcoord1.xy).x;
          u_xlat16_1 = (u_xlat10_0 + (-_Cutoff));
          u_xlatb0 = (u_xlat16_1<0);
          if(((int(u_xlatb0) * (-1))!=0))
          {
              discard;
          }
          out_f.color = float4(0, 0, 0, 0);
          return out_f;
      }
      
      
      ENDCG
      
    } // end phase
  }
  FallBack Off
}
