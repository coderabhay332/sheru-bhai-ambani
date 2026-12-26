Shader "WFX/Scroll/Multiply Soft Tint" {
	Properties {
		_TintColor ("Tint Color", Vector) = (0.5,0.5,0.5,0.5)
		_MainTex ("Texture", 2D) = "white" {}
		_ScrollSpeed ("Scroll Speed", Float) = 2
		}
	SubShader {
		Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
		Blend DstColor Zero
		Cull Off Lighting Off ZWrite Off
		Pass {
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"
			sampler2D _MainTex;
  float4 _TintColor;
  float _ScrollSpeed;
			float4 _MainTex_ST;
			struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
			struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
			v2f vert(appdata v) {
				v2f o; o.pos = UnityObjectToClipPos(v.vertex);
				o.uv = TRANSFORM_TEX(v.uv, _MainTex);
				o.color = v.color; return o;
			}
			fixed4 frag(v2f i) : SV_Target {
				float2 uv = i.uv; uv.x += _Time.y * _ScrollSpeed;
				fixed4 c = tex2D(_MainTex, uv);
				c *= _TintColor;
				c *= i.color * 2.0;
				return c;
			}
			ENDCG
		}
	}
	FallBack Off
}
