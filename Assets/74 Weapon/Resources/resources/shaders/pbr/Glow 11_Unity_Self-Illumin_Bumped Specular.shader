// Upgrade NOTE: commented out 'float4 unity_DynamicLightmapST', a built-in variable
// Upgrade NOTE: commented out 'float4 unity_LightmapST', a built-in variable

Shader "Glow 11/Unity/Self-Illumin/Bumped Specular"
{
  Properties
  {
    _Color ("Main Color", Color) = (1,1,1,1)
    _SpecColor ("Specular Color", Color) = (0.5,0.5,0.5,1)
    _Shininess ("Shininess", Range(0.01, 1)) = 0.078125
    _MainTex ("Base (RGB) Gloss (A)", 2D) = "white" {}
    _Speed ("x:U速度 y:V速度", Vector) = (0,0,0,0)
    _CubeMap ("CubeMap", Cube) = "" {}
    _RefAmount ("Reflect(X强度,Y边缘厚度,Z(AlphaTest域值),W:额外光照吸收系数)", Vector) = (1,0.5,0,1)
    _BumpMap ("Normalmap", 2D) = "bump" {}
    _FlowTex ("FlowTex", 2D) = "black" {}
    _FlowDir ("x:U速度 y:V速度  z:流光亮度 w:uv选择 ", Vector) = (1,1,1,0)
    _FlowColor ("流光颜色", Color) = (1,1,1,1)
    _DiffuseAlpha ("AlphaTest", 2D) = "black" {}
  }
  SubShader
  {
    Tags
    { 
      "RenderEffect" = "Glow11"
      "RenderType" = "Opaque"
    }
    LOD 400
    Pass // ind: 1, name: FORWARD
    {
      Name "FORWARD"
      Tags
      { 
        "LIGHTMODE" = "FORWARDBASE"
        "RenderEffect" = "Glow11"
        "RenderType" = "Opaque"
        "SHADOWSUPPORT" = "true"
      }
      LOD 400
      // m_ProgramMask = 6
      CGPROGRAM
      #pragma multi_compile DIRECTIONAL
      //#pragma target 4.0
      
      #pragma vertex vert
      #pragma fragment frag
      
      #include "UnityCG.cginc"
      #define conv_mxt4x4_0(mat4x4) float4(mat4x4[0].x,mat4x4[1].x,mat4x4[2].x,mat4x4[3].x)
      #define conv_mxt4x4_1(mat4x4) float4(mat4x4[0].y,mat4x4[1].y,mat4x4[2].y,mat4x4[3].y)
      #define conv_mxt4x4_2(mat4x4) float4(mat4x4[0].z,mat4x4[1].z,mat4x4[2].z,mat4x4[3].z)
      #define conv_mxt4x4_3(mat4x4) float4(mat4x4[0].w,mat4x4[1].w,mat4x4[2].w,mat4x4[3].w)
      
      
      #define CODE_BLOCK_VERTEX
      //uniform float4x4 unity_ObjectToWorld;
      //uniform float4x4 unity_WorldToObject;
      //uniform float4 unity_WorldTransformParams;
      //uniform float4x4 unity_MatrixVP;
      uniform float4 _MainTex_ST;
      uniform float4 _BumpMap_ST;
      uniform float4 _FlowTex_ST;
      //uniform float4 _Time;
      //uniform float3 _WorldSpaceCameraPos;
      //uniform float4 _WorldSpaceLightPos0;
      uniform float4 _LightColor0;
      uniform float4 _SpecColor;
      uniform float4 _Color;
      uniform float _Shininess;
      uniform float4 _RefAmount;
      uniform float4 _FlowDir;
      uniform float4 _FlowColor;
      uniform float2 _Speed;
      uniform sampler2D _MainTex;
      uniform sampler2D _DiffuseAlpha;
      uniform sampler2D _BumpMap;
      uniform sampler2D _FlowTex;
      uniform samplerCUBE _CubeMap;
      struct appdata_t
      {
          float4 vertex :POSITION0;
          float4 tangent :TANGENT0;
          float3 normal :NORMAL0;
          float4 texcoord :TEXCOORD0;
          float4 texcoord2 :TEXCOORD2;
      };
      
      struct OUT_Data_Vert
      {
          float4 texcoord :TEXCOORD0;
          float2 texcoord1 :TEXCOORD1;
          float4 texcoord2 :TEXCOORD2;
          float4 texcoord3 :TEXCOORD3;
          float4 texcoord4 :TEXCOORD4;
          float4 texcoord7 :TEXCOORD7;
          float4 vertex :SV_POSITION;
      };
      
      struct v2f
      {
          float4 texcoord :TEXCOORD0;
          float2 texcoord1 :TEXCOORD1;
          float4 texcoord2 :TEXCOORD2;
          float4 texcoord3 :TEXCOORD3;
          float4 texcoord4 :TEXCOORD4;
      };
      
      struct OUT_Data_Frag
      {
          float4 color :SV_Target0;
      };
      
      float4 u_xlat0;
      float4 u_xlat1;
      float4 u_xlat2;
      float3 u_xlat3;
      OUT_Data_Vert vert(appdata_t in_v)
      {
          OUT_Data_Vert out_v;
          u_xlat0 = (in_v.vertex.yyyy * conv_mxt4x4_1(unity_ObjectToWorld));
          u_xlat0 = ((conv_mxt4x4_0(unity_ObjectToWorld) * in_v.vertex.xxxx) + u_xlat0);
          u_xlat0 = ((conv_mxt4x4_2(unity_ObjectToWorld) * in_v.vertex.zzzz) + u_xlat0);
          u_xlat1 = (u_xlat0 + conv_mxt4x4_3(unity_ObjectToWorld));
          u_xlat0.xyz = ((conv_mxt4x4_3(unity_ObjectToWorld).xyz * in_v.vertex.www) + u_xlat0.xyz);
          out_v.vertex = mul(unity_MatrixVP, u_xlat1);
          out_v.texcoord.xy = TRANSFORM_TEX(in_v.texcoord.xy, _MainTex);
          out_v.texcoord.zw = TRANSFORM_TEX(in_v.texcoord.xy, _BumpMap);
          out_v.texcoord1.xy = TRANSFORM_TEX(in_v.texcoord2.xy, _FlowTex);
          out_v.texcoord2.w = u_xlat0.x;
          u_xlat1.y = dot(in_v.normal.xyz, conv_mxt4x4_0(unity_WorldToObject).xyz);
          u_xlat1.z = dot(in_v.normal.xyz, conv_mxt4x4_1(unity_WorldToObject).xyz);
          u_xlat1.x = dot(in_v.normal.xyz, conv_mxt4x4_2(unity_WorldToObject).xyz);
          u_xlat0.x = dot(u_xlat1.xyz, u_xlat1.xyz);
          u_xlat0.x = rsqrt(u_xlat0.x);
          u_xlat1.xyz = (u_xlat0.xxx * u_xlat1.xyz);
          u_xlat2.xyz = (in_v.tangent.yyy * conv_mxt4x4_1(unity_ObjectToWorld).yzx);
          u_xlat2.xyz = ((conv_mxt4x4_0(unity_ObjectToWorld).yzx * in_v.tangent.xxx) + u_xlat2.xyz);
          u_xlat2.xyz = ((conv_mxt4x4_2(unity_ObjectToWorld).yzx * in_v.tangent.zzz) + u_xlat2.xyz);
          u_xlat0.x = dot(u_xlat2.xyz, u_xlat2.xyz);
          u_xlat0.x = rsqrt(u_xlat0.x);
          u_xlat2.xyz = (u_xlat0.xxx * u_xlat2.xyz);
          u_xlat3.xyz = (u_xlat1.xyz * u_xlat2.xyz);
          u_xlat3.xyz = ((u_xlat1.zxy * u_xlat2.yzx) + (-u_xlat3.xyz));
          u_xlat0.x = (in_v.tangent.w * unity_WorldTransformParams.w);
          u_xlat3.xyz = (u_xlat0.xxx * u_xlat3.xyz);
          out_v.texcoord2.y = u_xlat3.x;
          out_v.texcoord2.x = u_xlat2.z;
          out_v.texcoord2.z = u_xlat1.y;
          out_v.texcoord3.x = u_xlat2.x;
          out_v.texcoord4.x = u_xlat2.y;
          out_v.texcoord3.z = u_xlat1.z;
          out_v.texcoord4.z = u_xlat1.x;
          out_v.texcoord3.w = u_xlat0.y;
          out_v.texcoord4.w = u_xlat0.z;
          out_v.texcoord3.y = u_xlat3.y;
          out_v.texcoord4.y = u_xlat3.z;
          out_v.texcoord7 = float4(0, 0, 0, 0);
          return out_v;
      }
      
      #define CODE_BLOCK_FRAGMENT
      float3 u_xlat0_d;
      float3 u_xlat16_0;
      int u_xlatb0;
      float2 u_xlat1_d;
      float3 u_xlat16_1;
      float4 u_xlat10_1;
      float3 u_xlat16_2;
      float3 u_xlat16_3;
      float3 u_xlat10_3;
      float3 u_xlat16_4;
      float3 u_xlat16_5;
      float u_xlat10_12;
      float u_xlat18;
      float u_xlat16_18;
      float u_xlat10_18;
      float u_xlat16_20;
      float u_xlat16_22;
      OUT_Data_Frag frag(v2f in_f)
      {
          OUT_Data_Frag out_f;
          u_xlat0_d.xy = ((_Speed.xy * _Time.yy) + in_f.texcoord.xy);
          u_xlat10_12 = tex2D(_DiffuseAlpha, u_xlat0_d.xy).w;
          u_xlat10_1 = tex2D(_MainTex, u_xlat0_d.xy);
          u_xlat16_2.x = (u_xlat10_12 + (-_RefAmount.z));
          u_xlatb0 = (u_xlat16_2.x<0);
          if(((int(u_xlatb0) * (-1))!=0))
          {
              discard;
          }
          u_xlat0_d.x = in_f.texcoord2.w;
          u_xlat0_d.y = in_f.texcoord3.w;
          u_xlat0_d.z = in_f.texcoord4.w;
          u_xlat0_d.xyz = ((-u_xlat0_d.xyz) + _WorldSpaceCameraPos.xyz);
          u_xlat18 = dot(u_xlat0_d.xyz, u_xlat0_d.xyz);
          u_xlat18 = rsqrt(u_xlat18);
          u_xlat16_2.xyz = ((u_xlat0_d.xyz * float3(u_xlat18, u_xlat18, u_xlat18)) + _WorldSpaceLightPos0.xyz);
          u_xlat0_d.xyz = (float3(u_xlat18, u_xlat18, u_xlat18) * u_xlat0_d.xyz);
          u_xlat16_2.xyz = normalize(u_xlat16_2.xyz);
          u_xlat10_3.xyz = tex2D(_BumpMap, in_f.texcoord.zw).xyz;
          u_xlat16_4.xyz = ((u_xlat10_3.xyz * float3(2, 2, 2)) + float3(-1, (-1), (-1)));
          u_xlat16_5.x = dot(in_f.texcoord2.xyz, u_xlat16_4.xyz);
          u_xlat16_5.y = dot(in_f.texcoord3.xyz, u_xlat16_4.xyz);
          u_xlat16_5.z = dot(in_f.texcoord4.xyz, u_xlat16_4.xyz);
          u_xlat16_3.xyz = normalize(u_xlat16_5.xyz);
          u_xlat16_2.x = dot(u_xlat16_3.xyz, u_xlat16_2.xyz);
          u_xlat16_2.x = max(u_xlat16_2.x, 0);
          u_xlat16_18 = log2(u_xlat16_2.x);
          u_xlat16_2.x = (_Shininess * 300);
          u_xlat16_18 = (u_xlat16_18 * u_xlat16_2.x);
          u_xlat16_18 = exp2(u_xlat16_18);
          u_xlat16_18 = (u_xlat10_1.w * u_xlat16_18);
          u_xlat16_2.xyz = (u_xlat10_1.xyz * _Color.xyz);
          u_xlat16_1.xyz = (float3(u_xlat16_18, u_xlat16_18, u_xlat16_18) * _SpecColor.xyz);
          u_xlat16_20 = dot((-u_xlat0_d.xyz), u_xlat16_3.xyz);
          u_xlat16_20 = (u_xlat16_20 + u_xlat16_20);
          u_xlat16_4.xyz = ((u_xlat16_3.xyz * (-float3(u_xlat16_20, u_xlat16_20, u_xlat16_20))) + (-u_xlat0_d.xyz));
          u_xlat16_20 = dot(u_xlat0_d.xyz, u_xlat16_3.xyz);
          u_xlat16_22 = dot(u_xlat16_3.xyz, _WorldSpaceLightPos0.xyz);
          u_xlat16_22 = max(u_xlat16_22, 0);
          u_xlat16_5.xyz = (float3(u_xlat16_22, u_xlat16_22, u_xlat16_22) * _LightColor0.xyz);
          u_xlat16_5.xyz = (u_xlat16_2.xyz * u_xlat16_5.xyz);
          u_xlat16_0.xyz = ((u_xlat16_5.xyz * _RefAmount.www) + u_xlat16_1.xyz);
          u_xlat16_18 = (u_xlat16_20 + (-_RefAmount.y));
          u_xlat16_18 = clamp(u_xlat16_18, 0, 1);
          u_xlat16_18 = (u_xlat16_18 + u_xlat16_18);
          u_xlat10_1.xzw = texCUBE(_CubeMap, u_xlat16_4.xyz).xyz;
          u_xlat16_1.xyz = (u_xlat16_1.yyy * u_xlat10_1.xzw);
          u_xlat16_1.xyz = (u_xlat16_1.xyz * _RefAmount.xxx);
          u_xlat16_0.xyz = ((u_xlat16_1.xyz * float3(u_xlat16_18, u_xlat16_18, u_xlat16_18)) + u_xlat16_0.xyz);
          u_xlat1_d.xy = ((-in_f.texcoord.xy) + in_f.texcoord1.xy);
          u_xlat1_d.xy = ((_FlowDir.ww * u_xlat1_d.xy) + in_f.texcoord.xy);
          u_xlat1_d.xy = ((_Time.xx * _FlowDir.xy) + u_xlat1_d.xy);
          u_xlat10_1.xyz = tex2D(_FlowTex, u_xlat1_d.xy).xyz;
          u_xlat10_18 = tex2D(_FlowTex, in_f.texcoord.xy).w;
          u_xlat16_4.xyz = (float3(u_xlat10_18, u_xlat10_18, u_xlat10_18) * _FlowColor.xyz);
          u_xlat16_1.xyz = (u_xlat10_1.xyz * u_xlat16_4.xyz);
          u_xlat16_2.xyz = ((u_xlat16_1.xyz * _FlowDir.zzz) + u_xlat16_2.xyz);
          out_f.color.xyz = (u_xlat16_0.xyz + u_xlat16_2.xyz);
          out_f.color.w = 1;
          return out_f;
      }
      
      
      ENDCG
      
    } // end phase
    Pass // ind: 2, name: FORWARD
    {
      Name "FORWARD"
      Tags
      { 
        "LIGHTMODE" = "FORWARDADD"
        "RenderEffect" = "Glow11"
        "RenderType" = "Opaque"
      }
      LOD 400
      ZWrite Off
      Blend One One
      // m_ProgramMask = 6
      CGPROGRAM
      #pragma multi_compile POINT
      //#pragma target 4.0
      
      #pragma vertex vert
      #pragma fragment frag
      
      #include "UnityCG.cginc"
      #define conv_mxt4x4_0(mat4x4) float4(mat4x4[0].x,mat4x4[1].x,mat4x4[2].x,mat4x4[3].x)
      #define conv_mxt4x4_1(mat4x4) float4(mat4x4[0].y,mat4x4[1].y,mat4x4[2].y,mat4x4[3].y)
      #define conv_mxt4x4_2(mat4x4) float4(mat4x4[0].z,mat4x4[1].z,mat4x4[2].z,mat4x4[3].z)
      #define conv_mxt4x4_3(mat4x4) float4(mat4x4[0].w,mat4x4[1].w,mat4x4[2].w,mat4x4[3].w)
      
      
      #define CODE_BLOCK_VERTEX
      //uniform float4x4 unity_ObjectToWorld;
      //uniform float4x4 unity_WorldToObject;
      //uniform float4 unity_WorldTransformParams;
      //uniform float4x4 unity_MatrixVP;
      uniform float4x4 unity_WorldToLight;
      uniform float4 _MainTex_ST;
      uniform float4 _BumpMap_ST;
      //uniform float4 _Time;
      //uniform float3 _WorldSpaceCameraPos;
      //uniform float4 _WorldSpaceLightPos0;
      uniform float4 _LightColor0;
      uniform float4 _SpecColor;
      uniform float4 _Color;
      uniform float _Shininess;
      uniform float4 _RefAmount;
      uniform float2 _Speed;
      uniform sampler2D _MainTex;
      uniform sampler2D _DiffuseAlpha;
      uniform sampler2D _BumpMap;
      uniform sampler2D _LightTexture0;
      uniform samplerCUBE _CubeMap;
      struct appdata_t
      {
          float4 vertex :POSITION0;
          float4 tangent :TANGENT0;
          float3 normal :NORMAL0;
          float4 texcoord :TEXCOORD0;
      };
      
      struct OUT_Data_Vert
      {
          float4 texcoord :TEXCOORD0;
          float3 texcoord1 :TEXCOORD1;
          float3 texcoord2 :TEXCOORD2;
          float3 texcoord3 :TEXCOORD3;
          float3 texcoord4 :TEXCOORD4;
          float3 texcoord5 :TEXCOORD5;
          float4 texcoord6 :TEXCOORD6;
          float4 vertex :SV_POSITION;
      };
      
      struct v2f
      {
          float4 texcoord :TEXCOORD0;
          float3 texcoord1 :TEXCOORD1;
          float3 texcoord2 :TEXCOORD2;
          float3 texcoord3 :TEXCOORD3;
          float3 texcoord4 :TEXCOORD4;
      };
      
      struct OUT_Data_Frag
      {
          float4 color :SV_Target0;
      };
      
      float4 u_xlat0;
      float4 u_xlat1;
      float4 u_xlat2;
      float3 u_xlat3;
      float u_xlat13;
      OUT_Data_Vert vert(appdata_t in_v)
      {
          OUT_Data_Vert out_v;
          out_v.vertex = UnityObjectToClipPos(in_v.vertex);
          out_v.texcoord.xy = TRANSFORM_TEX(in_v.texcoord.xy, _MainTex);
          out_v.texcoord.zw = TRANSFORM_TEX(in_v.texcoord.xy, _BumpMap);
          u_xlat1.y = dot(in_v.normal.xyz, conv_mxt4x4_0(unity_WorldToObject).xyz);
          u_xlat1.z = dot(in_v.normal.xyz, conv_mxt4x4_1(unity_WorldToObject).xyz);
          u_xlat1.x = dot(in_v.normal.xyz, conv_mxt4x4_2(unity_WorldToObject).xyz);
          u_xlat1.xyz = normalize(u_xlat1.xyz);
          u_xlat2.xyz = (in_v.tangent.yyy * conv_mxt4x4_1(unity_ObjectToWorld).yzx);
          u_xlat2.xyz = ((conv_mxt4x4_0(unity_ObjectToWorld).yzx * in_v.tangent.xxx) + u_xlat2.xyz);
          u_xlat2.xyz = ((conv_mxt4x4_2(unity_ObjectToWorld).yzx * in_v.tangent.zzz) + u_xlat2.xyz);
          u_xlat2.xyz = normalize(u_xlat2.xyz);
          u_xlat3.xyz = (u_xlat1.xyz * u_xlat2.xyz);
          u_xlat3.xyz = ((u_xlat1.zxy * u_xlat2.yzx) + (-u_xlat3.xyz));
          u_xlat13 = (in_v.tangent.w * unity_WorldTransformParams.w);
          u_xlat3.xyz = (float3(u_xlat13, u_xlat13, u_xlat13) * u_xlat3.xyz);
          out_v.texcoord1.y = u_xlat3.x;
          out_v.texcoord1.x = u_xlat2.z;
          out_v.texcoord1.z = u_xlat1.y;
          out_v.texcoord2.x = u_xlat2.x;
          out_v.texcoord3.x = u_xlat2.y;
          out_v.texcoord2.z = u_xlat1.z;
          out_v.texcoord3.z = u_xlat1.x;
          out_v.texcoord2.y = u_xlat3.y;
          out_v.texcoord3.y = u_xlat3.z;
          out_v.texcoord4.xyz = ((conv_mxt4x4_3(unity_ObjectToWorld).xyz * in_v.vertex.www) + u_xlat0.xyz);
          u_xlat0 = ((conv_mxt4x4_3(unity_ObjectToWorld) * in_v.vertex.wwww) + u_xlat0);
          u_xlat1.xyz = (u_xlat0.yyy * conv_mxt4x4_1(unity_WorldToLight).xyz);
          u_xlat1.xyz = ((conv_mxt4x4_0(unity_WorldToLight).xyz * u_xlat0.xxx) + u_xlat1.xyz);
          u_xlat0.xyz = ((conv_mxt4x4_2(unity_WorldToLight).xyz * u_xlat0.zzz) + u_xlat1.xyz);
          out_v.texcoord5.xyz = ((conv_mxt4x4_3(unity_WorldToLight).xyz * u_xlat0.www) + u_xlat0.xyz);
          out_v.texcoord6 = float4(0, 0, 0, 0);
          return out_v;
      }
      
      #define CODE_BLOCK_FRAGMENT
      float3 u_xlat0_d;
      float3 u_xlat16_0;
      float3 u_xlat10_0;
      int u_xlatb0;
      float3 u_xlat1_d;
      float4 u_xlat16_1;
      float4 u_xlat10_1;
      float3 u_xlat16_2;
      float3 u_xlat16_3;
      float3 u_xlat16_4;
      float3 u_xlat16_5;
      float3 u_xlat6;
      float3 u_xlat16_7;
      float3 u_xlat10_7;
      float u_xlat10_14;
      float u_xlat21;
      float u_xlat16_21;
      float u_xlat16_23;
      float u_xlat27;
      OUT_Data_Frag frag(v2f in_f)
      {
          OUT_Data_Frag out_f;
          u_xlat0_d.xy = ((_Speed.xy * _Time.yy) + in_f.texcoord.xy);
          u_xlat10_14 = tex2D(_DiffuseAlpha, u_xlat0_d.xy).w;
          u_xlat10_1 = tex2D(_MainTex, u_xlat0_d.xy);
          u_xlat16_2.x = (u_xlat10_14 + (-_RefAmount.z));
          u_xlatb0 = (u_xlat16_2.x<0);
          if(((int(u_xlatb0) * (-1))!=0))
          {
              discard;
          }
          u_xlat16_2.xyz = (u_xlat10_1.xyz * _Color.xyz);
          u_xlat0_d.xyz = (in_f.texcoord4.yyy * conv_mxt4x4_1(unity_WorldToLight).xyz);
          u_xlat0_d.xyz = ((conv_mxt4x4_0(unity_WorldToLight).xyz * in_f.texcoord4.xxx) + u_xlat0_d.xyz);
          u_xlat0_d.xyz = ((conv_mxt4x4_2(unity_WorldToLight).xyz * in_f.texcoord4.zzz) + u_xlat0_d.xyz);
          u_xlat0_d.xyz = (u_xlat0_d.xyz + conv_mxt4x4_3(unity_WorldToLight).xyz);
          u_xlat0_d.x = dot(u_xlat0_d.xyz, u_xlat0_d.xyz);
          u_xlat0_d.x = tex2D(_LightTexture0, u_xlat0_d.xx).x;
          u_xlat16_3.xyz = (u_xlat0_d.xxx * _LightColor0.xyz);
          u_xlat10_0.xyz = tex2D(_BumpMap, in_f.texcoord.zw).xyz;
          u_xlat16_4.xyz = ((u_xlat10_0.xyz * float3(2, 2, 2)) + float3(-1, (-1), (-1)));
          u_xlat16_5.x = dot(in_f.texcoord1.xyz, u_xlat16_4.xyz);
          u_xlat16_5.y = dot(in_f.texcoord2.xyz, u_xlat16_4.xyz);
          u_xlat16_5.z = dot(in_f.texcoord3.xyz, u_xlat16_4.xyz);
          u_xlat16_0.x = dot(u_xlat16_5.xyz, u_xlat16_5.xyz);
          u_xlat16_0.x = rsqrt(u_xlat16_0.x);
          u_xlat16_0.xyz = (u_xlat16_0.xxx * u_xlat16_5.xyz);
          u_xlat1_d.xyz = ((-in_f.texcoord4.xyz) + _WorldSpaceLightPos0.xyz);
          u_xlat21 = dot(u_xlat1_d.xyz, u_xlat1_d.xyz);
          u_xlat21 = rsqrt(u_xlat21);
          u_xlat6.xyz = (float3(u_xlat21, u_xlat21, u_xlat21) * u_xlat1_d.xyz);
          u_xlat16_23 = dot(u_xlat16_0.xyz, u_xlat6.xyz);
          u_xlat16_23 = max(u_xlat16_23, 0);
          u_xlat16_3.xyz = (float3(u_xlat16_23, u_xlat16_23, u_xlat16_23) * u_xlat16_3.xyz);
          u_xlat16_2.xyz = (u_xlat16_2.xyz * u_xlat16_3.xyz);
          u_xlat6.xyz = ((-in_f.texcoord4.xyz) + _WorldSpaceCameraPos.xyz);
          u_xlat6.xyz = normalize(u_xlat6.xyz);
          u_xlat16_3.xyz = ((u_xlat1_d.xyz * float3(u_xlat21, u_xlat21, u_xlat21)) + u_xlat6.xyz);
          u_xlat16_3.xyz = normalize(u_xlat16_3.xyz);
          u_xlat16_23 = dot(u_xlat16_0.xyz, u_xlat16_3.xyz);
          u_xlat16_23 = max(u_xlat16_23, 0);
          u_xlat16_21 = log2(u_xlat16_23);
          u_xlat16_23 = (_Shininess * 300);
          u_xlat16_21 = (u_xlat16_21 * u_xlat16_23);
          u_xlat16_21 = exp2(u_xlat16_21);
          u_xlat16_21 = (u_xlat10_1.w * u_xlat16_21);
          u_xlat16_1.xyz = (float3(u_xlat16_21, u_xlat16_21, u_xlat16_21) * _SpecColor.xyz);
          u_xlat16_1.xzw = ((u_xlat16_2.xyz * _RefAmount.www) + u_xlat16_1.xyz);
          u_xlat16_2.x = dot((-u_xlat6.xyz), u_xlat16_0.xyz);
          u_xlat16_2.x = (u_xlat16_2.x + u_xlat16_2.x);
          u_xlat16_2.xyz = ((u_xlat16_0.xyz * (-u_xlat16_2.xxx)) + (-u_xlat6.xyz));
          u_xlat16_23 = dot(u_xlat6.xyz, u_xlat16_0.xyz);
          u_xlat16_0.x = (u_xlat16_23 + (-_RefAmount.y));
          u_xlat16_0.x = clamp(u_xlat16_0.x, 0, 1);
          u_xlat16_0.x = (u_xlat16_0.x + u_xlat16_0.x);
          u_xlat10_7.xyz = texCUBE(_CubeMap, u_xlat16_2.xyz).xyz;
          u_xlat16_7.xyz = (u_xlat16_1.yyy * u_xlat10_7.xyz);
          u_xlat16_7.xyz = (u_xlat16_7.xyz * _RefAmount.xxx);
          u_xlat16_0.xyz = ((u_xlat16_7.xyz * u_xlat16_0.xxx) + u_xlat16_1.xzw);
          out_f.color.xyz = u_xlat16_0.xyz;
          out_f.color.w = 1;
          return out_f;
      }
      
      
      ENDCG
      
    } // end phase
    Pass // ind: 3, name: ShadowCaster
    {
      Name "ShadowCaster"
      Tags
      { 
        "LIGHTMODE" = "SHADOWCASTER"
        "RenderEffect" = "Glow11"
        "RenderType" = "Opaque"
        "SHADOWSUPPORT" = "true"
      }
      LOD 400
      // m_ProgramMask = 6
      CGPROGRAM
      #pragma multi_compile SHADOWS_DEPTH
      //#pragma target 4.0
      
      #pragma vertex vert
      #pragma fragment frag
      
      #include "UnityCG.cginc"
      #define conv_mxt4x4_0(mat4x4) float4(mat4x4[0].x,mat4x4[1].x,mat4x4[2].x,mat4x4[3].x)
      #define conv_mxt4x4_1(mat4x4) float4(mat4x4[0].y,mat4x4[1].y,mat4x4[2].y,mat4x4[3].y)
      #define conv_mxt4x4_2(mat4x4) float4(mat4x4[0].z,mat4x4[1].z,mat4x4[2].z,mat4x4[3].z)
      #define conv_mxt4x4_3(mat4x4) float4(mat4x4[0].w,mat4x4[1].w,mat4x4[2].w,mat4x4[3].w)
      
      
      #define CODE_BLOCK_VERTEX
      //uniform float4 _WorldSpaceLightPos0;
      //uniform float4 unity_LightShadowBias;
      //uniform float4x4 unity_ObjectToWorld;
      //uniform float4x4 unity_WorldToObject;
      //uniform float4x4 unity_MatrixVP;
      uniform float4 _MainTex_ST;
      //uniform float4 _Time;
      uniform float4 _RefAmount;
      uniform float2 _Speed;
      uniform sampler2D _DiffuseAlpha;
      struct appdata_t
      {
          float4 vertex :POSITION0;
          float3 normal :NORMAL0;
          float4 texcoord :TEXCOORD0;
      };
      
      struct OUT_Data_Vert
      {
          float2 texcoord1 :TEXCOORD1;
          float3 texcoord2 :TEXCOORD2;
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
      float4 u_xlat2;
      float u_xlat6;
      float u_xlat9;
      int u_xlatb9;
      OUT_Data_Vert vert(appdata_t in_v)
      {
          OUT_Data_Vert out_v;
          u_xlat0.x = dot(in_v.normal.xyz, conv_mxt4x4_0(unity_WorldToObject).xyz);
          u_xlat0.y = dot(in_v.normal.xyz, conv_mxt4x4_1(unity_WorldToObject).xyz);
          u_xlat0.z = dot(in_v.normal.xyz, conv_mxt4x4_2(unity_WorldToObject).xyz);
          u_xlat0.xyz = normalize(u_xlat0.xyz);
          u_xlat1 = mul(unity_ObjectToWorld, in_v.vertex);
          u_xlat2.xyz = (((-u_xlat1.xyz) * _WorldSpaceLightPos0.www) + _WorldSpaceLightPos0.xyz);
          u_xlat2.xyz = normalize(u_xlat2.xyz);
          u_xlat9 = dot(u_xlat0.xyz, u_xlat2.xyz);
          u_xlat9 = (((-u_xlat9) * u_xlat9) + 1);
          u_xlat9 = sqrt(u_xlat9);
          u_xlat9 = (u_xlat9 * unity_LightShadowBias.z);
          u_xlat0.xyz = (((-u_xlat0.xyz) * float3(u_xlat9, u_xlat9, u_xlat9)) + u_xlat1.xyz);
          u_xlatb9 = (unity_LightShadowBias.z!=0);
          u_xlat0.xyz = (int(u_xlatb9))?(u_xlat0.xyz):(u_xlat1.xyz);
          u_xlat0 = mul(unity_MatrixVP, u_xlat0);
          u_xlat1.x = (unity_LightShadowBias.x / u_xlat0.w);
          u_xlat1.x = clamp(u_xlat1.x, 0, 1);
          u_xlat6 = (u_xlat0.z + u_xlat1.x);
          u_xlat1.x = max((-u_xlat0.w), u_xlat6);
          out_v.vertex.xyw = u_xlat0.xyw;
          u_xlat0.x = ((-u_xlat6) + u_xlat1.x);
          out_v.vertex.z = ((unity_LightShadowBias.y * u_xlat0.x) + u_xlat6);
          out_v.texcoord1.xy = TRANSFORM_TEX(in_v.texcoord.xy, _MainTex);
          u_xlat0.xyz = (in_v.vertex.yyy * conv_mxt4x4_1(unity_ObjectToWorld).xyz);
          u_xlat0.xyz = ((conv_mxt4x4_0(unity_ObjectToWorld).xyz * in_v.vertex.xxx) + u_xlat0.xyz);
          u_xlat0.xyz = ((conv_mxt4x4_2(unity_ObjectToWorld).xyz * in_v.vertex.zzz) + u_xlat0.xyz);
          out_v.texcoord2.xyz = ((conv_mxt4x4_3(unity_ObjectToWorld).xyz * in_v.vertex.www) + u_xlat0.xyz);
          return out_v;
      }
      
      #define CODE_BLOCK_FRAGMENT
      float2 u_xlat0_d;
      float u_xlat10_0;
      int u_xlatb0;
      float u_xlat16_1;
      OUT_Data_Frag frag(v2f in_f)
      {
          OUT_Data_Frag out_f;
          u_xlat0_d.xy = ((_Speed.xy * _Time.yy) + in_f.texcoord1.xy);
          u_xlat10_0 = tex2D(_DiffuseAlpha, u_xlat0_d.xy).w;
          u_xlat16_1 = (u_xlat10_0 + (-_RefAmount.z));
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
    Pass // ind: 4, name: Meta
    {
      Name "Meta"
      Tags
      { 
        "LIGHTMODE" = "META"
        "RenderEffect" = "Glow11"
        "RenderType" = "Opaque"
      }
      LOD 400
      Cull Off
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
      //uniform float4x4 unity_ObjectToWorld;
      //uniform float4x4 unity_WorldToObject;
      //uniform float4 unity_WorldTransformParams;
      //uniform float4x4 unity_MatrixVP;
      // uniform float4 unity_LightmapST;
      // uniform float4 unity_DynamicLightmapST;
      uniform float4 unity_MetaVertexControl;
      uniform float4 _MainTex_ST;
      uniform float4 _FlowTex_ST;
      //uniform float4 _Time;
      uniform float4 _Color;
      uniform float4 _RefAmount;
      uniform float4 _FlowDir;
      uniform float4 _FlowColor;
      uniform float2 _Speed;
      uniform float4 unity_MetaFragmentControl;
      uniform float unity_OneOverOutputBoost;
      uniform float unity_MaxOutputValue;
      uniform float unity_UseLinearSpace;
      uniform sampler2D _MainTex;
      uniform sampler2D _DiffuseAlpha;
      uniform sampler2D _FlowTex;
      struct appdata_t
      {
          float4 vertex :POSITION0;
          float4 tangent :TANGENT0;
          float3 normal :NORMAL0;
          float4 texcoord :TEXCOORD0;
          float4 texcoord1 :TEXCOORD1;
          float4 texcoord2 :TEXCOORD2;
      };
      
      struct OUT_Data_Vert
      {
          float4 texcoord :TEXCOORD0;
          float4 texcoord1 :TEXCOORD1;
          float4 texcoord2 :TEXCOORD2;
          float4 texcoord3 :TEXCOORD3;
          float4 vertex :SV_POSITION;
      };
      
      struct v2f
      {
          float4 texcoord :TEXCOORD0;
      };
      
      struct OUT_Data_Frag
      {
          float4 color :SV_Target0;
      };
      
      float4 u_xlat0;
      int u_xlatb0;
      float4 u_xlat1;
      float3 u_xlat2;
      float3 u_xlat3;
      float u_xlat12;
      int u_xlatb12;
      OUT_Data_Vert vert(appdata_t in_v)
      {
          OUT_Data_Vert out_v;
          u_xlatb0 = (0<in_v.vertex.z);
          u_xlat0.z = (u_xlatb0)?(9.99999975E-05):(float(0));
          u_xlat0.xy = ((in_v.texcoord1.xy * unity_LightmapST.xy) + unity_LightmapST.zw);
          u_xlat0.xyz = (unity_MetaVertexControl.x)?(u_xlat0.xyz):(in_v.vertex.xyz);
          u_xlatb12 = (0<u_xlat0.z);
          u_xlat1.z = (u_xlatb12)?(9.99999975E-05):(float(0));
          u_xlat1.xy = ((in_v.texcoord2.xy * unity_DynamicLightmapST.xy) + unity_DynamicLightmapST.zw);
          u_xlat0.xyz = (unity_MetaVertexControl.y)?(u_xlat1.xyz):(u_xlat0.xyz);
          out_v.vertex = mul(unity_MatrixVP, float4(u_xlat0.xyz,1.0));
          out_v.texcoord.xy = TRANSFORM_TEX(in_v.texcoord.xy, _MainTex);
          out_v.texcoord.zw = TRANSFORM_TEX(in_v.texcoord2.xy, _FlowTex);
          u_xlat0.y = dot(in_v.normal.xyz, conv_mxt4x4_0(unity_WorldToObject).xyz);
          u_xlat0.z = dot(in_v.normal.xyz, conv_mxt4x4_1(unity_WorldToObject).xyz);
          u_xlat0.x = dot(in_v.normal.xyz, conv_mxt4x4_2(unity_WorldToObject).xyz);
          u_xlat0.xyz = normalize(u_xlat0.xyz);
          u_xlat1.xyz = (in_v.tangent.yyy * conv_mxt4x4_1(unity_ObjectToWorld).yzx);
          u_xlat1.xyz = ((conv_mxt4x4_0(unity_ObjectToWorld).yzx * in_v.tangent.xxx) + u_xlat1.xyz);
          u_xlat1.xyz = ((conv_mxt4x4_2(unity_ObjectToWorld).yzx * in_v.tangent.zzz) + u_xlat1.xyz);
          u_xlat1.xyz = normalize(u_xlat1.xyz);
          u_xlat2.xyz = (u_xlat0.xyz * u_xlat1.xyz);
          u_xlat2.xyz = ((u_xlat0.zxy * u_xlat1.yzx) + (-u_xlat2.xyz));
          u_xlat12 = (in_v.tangent.w * unity_WorldTransformParams.w);
          u_xlat2.xyz = (float3(u_xlat12, u_xlat12, u_xlat12) * u_xlat2.xyz);
          out_v.texcoord1.y = u_xlat2.x;
          u_xlat3.xyz = (in_v.vertex.yyy * conv_mxt4x4_1(unity_ObjectToWorld).xyz);
          u_xlat3.xyz = ((conv_mxt4x4_0(unity_ObjectToWorld).xyz * in_v.vertex.xxx) + u_xlat3.xyz);
          u_xlat3.xyz = ((conv_mxt4x4_2(unity_ObjectToWorld).xyz * in_v.vertex.zzz) + u_xlat3.xyz);
          u_xlat3.xyz = ((conv_mxt4x4_3(unity_ObjectToWorld).xyz * in_v.vertex.www) + u_xlat3.xyz);
          out_v.texcoord1.w = u_xlat3.x;
          out_v.texcoord1.x = u_xlat1.z;
          out_v.texcoord1.z = u_xlat0.y;
          out_v.texcoord2.x = u_xlat1.x;
          out_v.texcoord3.x = u_xlat1.y;
          out_v.texcoord2.z = u_xlat0.z;
          out_v.texcoord3.z = u_xlat0.x;
          out_v.texcoord2.w = u_xlat3.y;
          out_v.texcoord3.w = u_xlat3.z;
          out_v.texcoord2.y = u_xlat2.y;
          out_v.texcoord3.y = u_xlat2.z;
          return out_v;
      }
      
      #define CODE_BLOCK_FRAGMENT
      float3 u_xlat0_d;
      float4 u_xlat16_0;
      float4 u_xlat10_0;
      int u_xlatb0_d;
      float4 u_xlat16_1;
      float3 u_xlat16_2;
      float3 u_xlat3_d;
      float3 u_xlat16_3;
      float u_xlat10_8;
      float u_xlat12_d;
      float u_xlat10_12;
      int u_xlatb12_d;
      float u_xlat16_13;
      OUT_Data_Frag frag(v2f in_f)
      {
          OUT_Data_Frag out_f;
          u_xlat0_d.xy = ((_Speed.xy * _Time.yy) + in_f.texcoord.xy);
          u_xlat10_8 = tex2D(_DiffuseAlpha, u_xlat0_d.xy).w;
          u_xlat10_0.xyw = tex2D(_MainTex, u_xlat0_d.xy).xyz;
          u_xlat16_1.xyz = (u_xlat10_0.xyw * _Color.xyz);
          u_xlat16_13 = (u_xlat10_8 + (-_RefAmount.z));
          u_xlatb0_d = (u_xlat16_13<0);
          if(((int(u_xlatb0_d) * (-1))!=0))
          {
              discard;
          }
          u_xlat0_d.xy = ((-in_f.texcoord.xy) + in_f.texcoord.zw);
          u_xlat0_d.xy = ((_FlowDir.ww * u_xlat0_d.xy) + in_f.texcoord.xy);
          u_xlat0_d.xy = ((_Time.xx * _FlowDir.xy) + u_xlat0_d.xy);
          u_xlat10_0.xyz = tex2D(_FlowTex, u_xlat0_d.xy).xyz;
          u_xlat10_12 = tex2D(_FlowTex, in_f.texcoord.xy).w;
          u_xlat16_2.xyz = (float3(u_xlat10_12, u_xlat10_12, u_xlat10_12) * _FlowColor.xyz);
          u_xlat16_0.xyz = (u_xlat10_0.xyz * u_xlat16_2.xyz);
          u_xlat16_2.xyz = ((u_xlat16_0.xyz * _FlowDir.zzz) + u_xlat16_1.xyz);
          u_xlat16_0.xyz = log2(u_xlat16_1.xyz);
          u_xlat16_3.xyz = ((u_xlat16_2.xyz * float3(0.305306017, 0.305306017, 0.305306017)) + float3(0.682171106, 0.682171106, 0.682171106));
          u_xlat16_3.xyz = ((u_xlat16_2.xyz * u_xlat16_3.xyz) + float3(0.0125228781, 0.0125228781, 0.0125228781));
          u_xlat3_d.xyz = (u_xlat16_2.xyz * u_xlat16_3.xyz);
          u_xlatb12_d = (float4(0, 0, 0, 0).x != float4(unity_UseLinearSpace, unity_UseLinearSpace, unity_UseLinearSpace, unity_UseLinearSpace).x && float4(0, 0, 0, 0).y != float4(unity_UseLinearSpace, unity_UseLinearSpace, unity_UseLinearSpace, unity_UseLinearSpace).y && float4(0, 0, 0, 0).z != float4(unity_UseLinearSpace, unity_UseLinearSpace, unity_UseLinearSpace, unity_UseLinearSpace).z && float4(0, 0, 0, 0).w != float4(unity_UseLinearSpace, unity_UseLinearSpace, unity_UseLinearSpace, unity_UseLinearSpace).w);
          u_xlat16_1.xyz = (int(u_xlatb12_d))?(u_xlat16_2.xyz):(u_xlat3_d.xyz);
          u_xlat12_d = unity_OneOverOutputBoost;
          u_xlat12_d = clamp(u_xlat12_d, 0, 1);
          u_xlat0_d.xyz = (u_xlat16_0.xyz * float3(u_xlat12_d, u_xlat12_d, u_xlat12_d));
          u_xlat0_d.xyz = exp2(u_xlat0_d.xyz);
          u_xlat0_d.xyz = min(u_xlat0_d.xyz, float3(float3(unity_MaxOutputValue, unity_MaxOutputValue, unity_MaxOutputValue)));
          u_xlat16_0.xyz = (unity_MetaFragmentControl.x)?(u_xlat0_d.xyz):(float3(0, 0, 0));
          u_xlat16_0.w = (unity_MetaFragmentControl.x)?(1):(0);
          u_xlat16_1.w = 1;
          out_f.color = (unity_MetaFragmentControl.y)?(u_xlat16_1):(u_xlat16_0);
          return out_f;
      }
      
      
      ENDCG
      
    } // end phase
  }
  FallBack "Custom/Common/MobileDiffuse"
}
