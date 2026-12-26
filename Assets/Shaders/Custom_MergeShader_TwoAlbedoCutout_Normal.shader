Shader "Custom/MergeShader_TwoAlbedoCutout_Normal" {
	Properties {
		_Color ("Base Tint", Vector) = (1,1,1,1)
		_MainTex ("Base Albedo (RGBA)", 2D) = "white" {}
		_MainTex2 ("Overlay Albedo (RGBA)", 2D) = "white" {}
		_Glossiness ("Smoothness", Range(0, 1)) = 0.5
		_Metallic ("Metallic", Range(0, 1)) = 0
		_Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5
		_Blend2 ("Overlay Blend (0-1)", Range(0, 1)) = 1
		_UseMultiply ("Use Multiply (0=Lerp,1=Multiply)", Range(0, 1)) = 0
		_BumpMap ("Normal Map", 2D) = "bump" {}
		_BumpScale ("Normal Strength", Range(0, 2)) = 1
		}
	SubShader {
		Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
		LOD 200
		Cull Off
		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows alphatest:_Cutoff addshadow
		#pragma target 3.0
		#include "UnityCG.cginc"
		sampler2D _MainTex;
  float4 _Color;
  float _Cutoff;
  float _Glossiness;
  float _Metallic;
  sampler2D _MainTex2;
  float _Blend2;
  sampler2D _BumpMap;
  float _BumpScale;
		struct Input { float2 uv_MainTex; float2 uv_MainTex2; float2 uv_BumpMap; }
		void surf(Input IN, inout SurfaceOutputStandard o) {
			fixed4 c = tex2D(_MainTex, IN.uv_MainTex);
			fixed4 c2 = tex2D(_MainTex2, IN.uv_MainTex2);
			c = lerp(c, c2, _Blend2);
			c *= _Color;
			o.Albedo = c.rgb;
			o.Alpha = c.a;
			o.Metallic = _Metallic;
			o.Smoothness = _Glossiness;
			o.Normal = UnpackScaleNormal(tex2D(_BumpMap, IN.uv_BumpMap), _BumpScale);
		}
		ENDCG
	}
	FallBack "Diffuse"
}
