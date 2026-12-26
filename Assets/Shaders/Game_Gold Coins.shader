Shader "Game/Gold Coins" {
	Properties {
		_MainTex ("Coins (light and dark)", 2D) = "white" {}
		_CoinContrast ("Coin Contrast (0 = plain gold, 1 = full picture)", Range(0, 1)) = 0.6
		_Color ("Gold", Vector) = (0.88,0.6,0.17,1)
		_Metallic ("Metallic", Range(0, 1)) = 1
		_Glossiness ("Smoothness", Range(0, 1)) = 0.6
		[HDR] _EmissionColor ("Own Light", Vector) = (0.3,0.18,0.03,1)
		[HDR] _RimColor ("Edge Glow", Vector) = (1,0.72,0.25,1)
		_RimWidth ("Edge Glow Width (smaller = wider)", Range(0.5, 8)) = 2
		_Breath ("How much it breathes", Range(0, 1)) = 0.3
		_BreathSpeed ("Breathing Speed", Float) = 1.8
		[HDR] _ShineColor ("Shine Colour (black = no shine)", Vector) = (1,0.85,0.55,1)
		_ShineWidth ("Shine Width (part of the screen)", Range(0.01, 0.5)) = 0.08
		_ShineSpeed ("Shine Speed (screens per second)", Float) = 2.5
		_ShineEvery ("Shine Every (seconds)", Float) = 5
		}
	SubShader {
		Tags { "RenderType"="Opaque" }
		LOD 200
		
		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows
		#pragma target 3.0
		#include "UnityCG.cginc"
		sampler2D _MainTex;
  float4 _Color;
  float _Glossiness;
  float _Metallic;
  float4 _EmissionColor;
		struct Input { float2 uv_MainTex; }
		void surf(Input IN, inout SurfaceOutputStandard o) {
			fixed4 c = tex2D(_MainTex, IN.uv_MainTex);
			c *= _Color;
			o.Albedo = c.rgb;
			o.Alpha = c.a;
			o.Metallic = _Metallic;
			o.Smoothness = _Glossiness;
			o.Emission = _EmissionColor.rgb;
		}
		ENDCG
	}
	FallBack "Diffuse"
}
