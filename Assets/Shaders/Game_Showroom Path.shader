Shader "Game/Showroom Path" {
	Properties {
		_MainTex ("Arrow (white on clear)", 2D) = "white" {}
		_Color ("Colour", Vector) = (1,0.78,0.35,1)
		_Spacing ("Arrow Spacing (m)", Float) = 1.3
		_Speed ("Speed (arrows a second)", Float) = 1.1
		_Glow ("Brightness", Range(0, 3)) = 1.4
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
			sampler2D _MainTex;
  float4 _Color;
			float4 _MainTex_ST;
			struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
			struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
			v2f vert(appdata v) {
				v2f o; o.pos = UnityObjectToClipPos(v.vertex);
				o.uv = TRANSFORM_TEX(v.uv, _MainTex);
				o.color = v.color; return o;
			}
			fixed4 frag(v2f i) : SV_Target {
				float2 uv = i.uv; 
				fixed4 c = tex2D(_MainTex, uv);
				c *= _Color;
				c *= i.color * 1.0;
				return c;
			}
			ENDCG
		}
	}
	FallBack Off
}
