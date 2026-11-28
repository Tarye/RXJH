Shader "Custom/RimLight/Diffuse"
{
  Properties
  {
    _MainTex ("Texture", 2D) = "white" {}
    _MainColor ("Main Color", Color) = (0.56,0.56,0.56,0.56)
    _RimColor ("Rim Color", Color) = (0.353,0.353,0.353,0)
    _LightArgs ("x:MainColor Scale y:Light Scale z:Unused w: Rim Power", Vector) = (1,0.21,0,3)
    _UIRimMask ("UI Rim Mask", Vector) = (1,1,0,0)
    _FlowColor ("Flow Color", Color) = (1,1,1,0)
    _FlowTex ("FlowTex", 2D) = "black" {}
    _FlowDir ("x:U速度 y:V速度  z:流光亮度 ", Vector) = (1,1,1,0)
  }
  SubShader
  {
    Tags
    { 
      "QUEUE" = "Geometry+2"
      "RenderType" = "Opaque"
    }
    LOD 200
    Pass // ind: 1, name: Basic
    {
      Name "Basic"
      Tags
      { 
        "LIGHTMODE" = "FORWARDBASE"
        "QUEUE" = "Geometry+2"
        "RenderType" = "Opaque"
      }
      LOD 200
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
      float4 u_xlat0_d;
      float4 u_xlat1_d;
      float4 u_xlat16_1;
      float3 u_xlat10_1;
      float3 u_xlat16_2;
      float3 u_xlat16_3_d;
      OUT_Data_Frag frag(v2f in_f)
      {
          OUT_Data_Frag out_f;
          u_xlat0_d.xy = TRANSFORM_TEX(in_f.texcoord.xy, _FlowTex);
          u_xlat0_d.xy = ((_Time.xx * _FlowDir.xy) + u_xlat0_d.xy);
          u_xlat0_d.yz = tex2D(_FlowTex, u_xlat0_d.xy).yz;
          u_xlat0_d.x = float(0);
          u_xlat0_d.w = float(1);
          u_xlat1_d.xyz = ((_FlowColor.xyz * u_xlat0_d.yyy) + (-u_xlat0_d.xyz));
          u_xlat1_d.w = 0;
          u_xlat0_d = ((_FlowColor.xxxx * u_xlat1_d) + u_xlat0_d);
          u_xlat10_1.x = tex2D(_FlowTex, in_f.texcoord.xy).x;
          u_xlat0_d = (u_xlat0_d * u_xlat10_1.xxxx);
          u_xlat16_2.x = dot(in_f.texcoord3.xyz, in_f.vs_NORMAL0.xyz);
          u_xlat16_2.x = ((-abs(u_xlat16_2.x)) + 1);
          u_xlat16_2.x = log2(u_xlat16_2.x);
          u_xlat16_2.x = (u_xlat16_2.x * _LightArgs.w);
          u_xlat16_2.x = exp2(u_xlat16_2.x);
          u_xlat16_2.xyz = (u_xlat16_2.xxx * _RimColor.xyz);
          u_xlat16_2.xyz = clamp(u_xlat16_2.xyz, 0, 1);
          u_xlat10_1.xyz = tex2D(_MainTex, in_f.texcoord.xy).xyz;
          u_xlat16_3_d.xyz = ((_LightArgs.yyy * in_f.texcoord2.xyz) + _LightArgs.xxx);
          u_xlat16_1.xyz = ((u_xlat10_1.xyz * u_xlat16_3_d.xyz) + u_xlat16_2.xyz);
          u_xlat16_1.w = 1;
          out_f.color = ((u_xlat0_d * _FlowDir.zzzz) + u_xlat16_1);
          return out_f;
      }
      
      
      ENDCG
      
    } // end phase
  }
  FallBack "Custom/Common/MobileDiffuse"
}
