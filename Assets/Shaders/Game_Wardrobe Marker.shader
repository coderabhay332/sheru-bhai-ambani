Shader "Game/Wardrobe Marker" {
	Properties {
		_MainTex ("Picture (white on black)", 2D) = "black" {}
		[HDR] _Color ("Colour", Vector) = (1,0.8,0.2,1)
		_Spin ("Turn speed (pictures per second)", Float) = 0
		_Pulse ("How much it pulses", Range(0, 1)) = 0.3
		_PulseSpeed ("Pulse speed", Float) = 3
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
