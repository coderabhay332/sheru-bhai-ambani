Shader "Custom/MobileBodyShader" {
	Properties {
		_MainBodyColor ("Main Body Color", Vector) = (1,1,1,1)
		_MainBodyTex ("Main Body Texture (RGB)", 2D) = "white" {}
		_Glossiness ("Smoothness", Range(0, 1)) = 0.5
		_Metallic ("Metallic", Range(0, 1)) = 0
		}
	SubShader {
		Tags { "RenderType"="Opaque" }
		LOD 200
		
		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows
		#pragma target 3.0
		#include "UnityCG.cginc"
		sampler2D _MainBodyTex;
  float4 _MainBodyColor;
  float _Glossiness;
  float _Metallic;
		struct Input { float2 uv_MainBodyTex; }
		void surf(Input IN, inout SurfaceOutputStandard o) {
			fixed4 c = tex2D(_MainBodyTex, IN.uv_MainBodyTex);
			c *= _MainBodyColor;
			o.Albedo = c.rgb;
			o.Alpha = c.a;
			o.Metallic = _Metallic;
			o.Smoothness = _Glossiness;
		}
		ENDCG
	}
	FallBack "Diffuse"
}
