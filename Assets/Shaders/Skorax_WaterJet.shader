Shader "Skorax/WaterJet" {
	Properties {
		_Color ("Water Colour", Vector) = (0.93,0.97,1,0.85)
		_Noise ("Noise", 2D) = "white" {}
		_Speed ("Flow Speed", Float) = 2.5
		_Wobble ("Wobble", Float) = 0.03
		}
	SubShader {
		Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
		Blend SrcAlpha OneMinusSrcAlpha
		Cull Off Lighting Off ZWrite Off
		Pass {
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"
			float4 _Color;
			
			struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
			struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
			v2f vert(appdata v) {
				v2f o; o.pos = UnityObjectToClipPos(v.vertex);
				o.uv = v.uv;
				o.color = v.color; return o;
			}
			fixed4 frag(v2f i) : SV_Target {
				float2 uv = i.uv; 
				fixed4 c = fixed4(1,1,1,1);
				c *= _Color;
				c *= i.color * 1.0;
				return c;
			}
			ENDCG
		}
	}
	FallBack Off
}
