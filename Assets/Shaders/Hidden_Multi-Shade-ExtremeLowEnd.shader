Shader "Hidden/Multi-Shade-ExtremeLowEnd" {
	Properties {
		_MainTex ("Texture", 2D) = "white" {}
		_Cont ("Contrast", Range(0, 0.25)) = 0
		}
	SubShader {
		Tags { "RenderType"="Opaque" }
		LOD 200
		
		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows
		#pragma target 3.0
		#include "UnityCG.cginc"
		sampler2D _MainTex;
		struct Input { float2 uv_MainTex; }
		void surf(Input IN, inout SurfaceOutputStandard o) {
			fixed4 c = tex2D(_MainTex, IN.uv_MainTex);
			o.Albedo = c.rgb;
			o.Alpha = c.a;
			o.Metallic = 0;
			o.Smoothness = 0.3;
		}
		ENDCG
	}
	FallBack "Diffuse"
}
