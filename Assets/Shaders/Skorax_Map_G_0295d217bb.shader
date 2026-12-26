Shader "Skorax/Map/G_0295d217bb" {
	Properties {
		_T0 ("T0", 2D) = "gray" {}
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
		_P12 ("P12", Vector) = (0,0,0,0)
		_P13 ("P13", Vector) = (0,0,0,0)
		_P14 ("P14", Vector) = (0,0,0,0)
		_P15 ("P15", Vector) = (0,0,0,0)
		_P16 ("P16", Vector) = (0,0,0,0)
		_P17 ("P17", Vector) = (0,0,0,0)
		_P18 ("P18", Vector) = (0,0,0,0)
		_P19 ("P19", Vector) = (0,0,0,0)
		_P20 ("P20", Vector) = (0,0,0,0)
		_P21 ("P21", Vector) = (0,0,0,0)
		_P22 ("P22", Vector) = (0,0,0,0)
		_P23 ("P23", Vector) = (0,0,0,0)
		_P24 ("P24", Vector) = (0,0,0,0)
		_P25 ("P25", Vector) = (0,0,0,0)
		_P26 ("P26", Vector) = (0,0,0,0)
		}
	SubShader {
		Tags { "RenderType"="Opaque" }
		LOD 200
		
		CGPROGRAM
		#pragma surface surf Standard fullforwardshadows
		#pragma target 3.0
		#include "UnityCG.cginc"
		sampler2D _T0;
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
