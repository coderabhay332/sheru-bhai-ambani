Shader "Skorax/Map/G_eedb619d7b" {
	Properties {
		_T0 ("T0", 2D) = "gray" {}
		_T1 ("T1", 2D) = "gray" {}
		_P0 ("P0", Vector) = (0,0,0,0)
		_P1 ("P1", Vector) = (0,0,0,0)
		_P2 ("P2", Vector) = (0,0,0,0)
		_P3 ("P3", Vector) = (0,0,0,0)
		_P4 ("P4", Vector) = (0,0,0,0)
		_P5 ("P5", Vector) = (0,0,0,0)
		_P6 ("P6", Vector) = (0,0,0,0)
		_P7 ("P7", Vector) = (0,0,0,0)
		_P8 ("P8", Vector) = (0,0,0,0)
		_P9 ("P9", Vector) = (0,0,0,0)
		_P10 ("P10", Vector) = (0,0,0,0)
		_P11 ("P11", Vector) = (0,0,0,0)
		_Cutoff ("Alpha cut-off", Range(0, 1)) = 0.5
		}
	SubShader {
		Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
		LOD 200
		Cull Off
		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows alphatest:_Cutoff addshadow
		#pragma target 3.0
		#include "UnityCG.cginc"
		sampler2D _T0;
  float _Cutoff;
		struct Input { float2 uv_T0; }
		void surf(Input IN, inout SurfaceOutputStandard o) {
			fixed4 c = tex2D(_T0, IN.uv_T0);
			o.Albedo = c.rgb;
			o.Alpha = c.a;
			o.Metallic = 0;
			o.Smoothness = 0.3;
		}
		ENDCG
	}
	FallBack "Diffuse"
}
