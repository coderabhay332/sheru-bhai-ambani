Shader "Game/Gold Paint" {
	Properties {
		_Color ("Gold", Vector) = (0.88,0.6,0.17,1)
		_Metallic ("Metallic", Range(0, 1)) = 1
		_Glossiness ("Smoothness", Range(0, 1)) = 0.85
		[HDR] _EmissionColor ("Own Light", Vector) = (0.3,0.18,0.03,1)
		[HDR] _RimColor ("Edge Glow", Vector) = (1,0.72,0.25,1)
		_RimWidth ("Edge Glow Width (smaller = wider)", Range(0.5, 8)) = 2
		_Breath ("How much it breathes", Range(0, 1)) = 0.3
		_BreathSpeed ("Breathing Speed", Float) = 1.8
		[HDR] _ShineColor ("Shine Colour (black = no shine)", Vector) = (1,0.85,0.55,1)
		_ShineWidth ("Shine Width (part of the screen)", Range(0.01, 0.5)) = 0.08
		_ShineSpeed ("Shine Speed (screens per second)", Float) = 2.5
		_ShineEvery ("Shine Every (seconds)", Float) = 3.5
		}
	SubShader {
		Tags { "RenderType"="Opaque" }
		LOD 200
		
		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows
		#pragma target 3.0
		#include "UnityCG.cginc"
		float4 _Color;
  float _Glossiness;
  float _Metallic;
  float4 _EmissionColor;
		struct Input { float2 dummyUV; }
		void surf(Input IN, inout SurfaceOutputStandard o) {
			fixed4 c = fixed4(0.5,0.5,0.5,1);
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
