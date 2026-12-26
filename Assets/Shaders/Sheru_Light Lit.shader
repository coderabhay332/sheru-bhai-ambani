Shader "Sheru/Light Lit" {
	Properties {
		_Color ("Colour", Vector) = (1,1,1,1)
		_MainTex ("Picture", 2D) = "white" {}
		_EmissionColor ("Glow colour", Vector) = (0,0,0,1)
		_EmissionMap ("Glow picture", 2D) = "white" {}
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
  float4 _EmissionColor;
		struct Input { float2 uv_MainTex; }
		void surf(Input IN, inout SurfaceOutputStandard o) {
			fixed4 c = tex2D(_MainTex, IN.uv_MainTex);
			c *= _Color;
			o.Albedo = c.rgb;
			o.Alpha = c.a;
			o.Metallic = 0;
			o.Smoothness = 0.3;
			o.Emission = _EmissionColor.rgb;
		}
		ENDCG
	}
	FallBack "Diffuse"
}
