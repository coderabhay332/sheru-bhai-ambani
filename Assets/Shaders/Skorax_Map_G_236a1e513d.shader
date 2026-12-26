Shader "Skorax/Map/G_236a1e513d" {
	Properties {
		_T0 ("T0", 2D) = "gray" {}
		_T1 ("T1", 2D) = "gray" {}
		_T2 ("T2", 2D) = "gray" {}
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
		_P27 ("P27", Vector) = (0,0,0,0)
		_P28 ("P28", Vector) = (0,0,0,0)
		_P29 ("P29", Vector) = (0,0,0,0)
		_P30 ("P30", Vector) = (0,0,0,0)
		_P31 ("P31", Vector) = (0,0,0,0)
		_P32 ("P32", Vector) = (0,0,0,0)
		_P33 ("P33", Vector) = (0,0,0,0)
		_P34 ("P34", Vector) = (0,0,0,0)
		_P35 ("P35", Vector) = (0,0,0,0)
		_P36 ("P36", Vector) = (0,0,0,0)
		_P37 ("P37", Vector) = (0,0,0,0)
		_P38 ("P38", Vector) = (0,0,0,0)
		_P39 ("P39", Vector) = (0,0,0,0)
		_P40 ("P40", Vector) = (0,0,0,0)
		_P41 ("P41", Vector) = (0,0,0,0)
		_P42 ("P42", Vector) = (0,0,0,0)
		_P43 ("P43", Vector) = (0,0,0,0)
		_P44 ("P44", Vector) = (0,0,0,0)
		_P45 ("P45", Vector) = (0,0,0,0)
		_P46 ("P46", Vector) = (0,0,0,0)
		_P47 ("P47", Vector) = (0,0,0,0)
		_P48 ("P48", Vector) = (0,0,0,0)
		_P49 ("P49", Vector) = (0,0,0,0)
		_P50 ("P50", Vector) = (0,0,0,0)
		_P51 ("P51", Vector) = (0,0,0,0)
		_P52 ("P52", Vector) = (0,0,0,0)
		_P53 ("P53", Vector) = (0,0,0,0)
		_P54 ("P54", Vector) = (0,0,0,0)
		_P55 ("P55", Vector) = (0,0,0,0)
		_P56 ("P56", Vector) = (0,0,0,0)
		_P57 ("P57", Vector) = (0,0,0,0)
		_P58 ("P58", Vector) = (0,0,0,0)
		_P59 ("P59", Vector) = (0,0,0,0)
		_P60 ("P60", Vector) = (0,0,0,0)
		_P61 ("P61", Vector) = (0,0,0,0)
		_P62 ("P62", Vector) = (0,0,0,0)
		_P63 ("P63", Vector) = (0,0,0,0)
		_P64 ("P64", Vector) = (0,0,0,0)
		_P65 ("P65", Vector) = (0,0,0,0)
		_P66 ("P66", Vector) = (0,0,0,0)
		_P67 ("P67", Vector) = (0,0,0,0)
		_P68 ("P68", Vector) = (0,0,0,0)
		_P69 ("P69", Vector) = (0,0,0,0)
		_P70 ("P70", Vector) = (0,0,0,0)
		_P71 ("P71", Vector) = (0,0,0,0)
		_P72 ("P72", Vector) = (0,0,0,0)
		_P73 ("P73", Vector) = (0,0,0,0)
		_P74 ("P74", Vector) = (0,0,0,0)
		_P75 ("P75", Vector) = (0,0,0,0)
		_P76 ("P76", Vector) = (0,0,0,0)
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
