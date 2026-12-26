Shader "Sheru/Light Water" {
	Properties {
		_Reflection ("Sky reflection strength", Range(0, 1)) = 1
		}
	SubShader {
		Tags { "Queue"="Transparent" "RenderType"="Transparent" }
		CGPROGRAM
		#pragma surface surf Standard alpha:fade
		#pragma target 3.0
		struct Input { float3 worldPos; };
		void surf(Input IN, inout SurfaceOutputStandard o) {
			float w = sin(IN.worldPos.x * 0.7 + _Time.y) * 0.5 + sin(IN.worldPos.z * 0.9 + _Time.y * 1.3) * 0.5;
			o.Albedo = fixed3(0.05,0.3,0.45) + w * 0.03;
			o.Metallic = 0; o.Smoothness = 0.9; o.Alpha = 0.75;
		}
		ENDCG
	}
	FallBack "Diffuse"
}
