Shader "Hovl/Particles/Explosion" {
	Properties {
		_Noise ("Noise", 2D) = "white" {}
		_FinalEmission ("Final Emission", Float) = 1
		_Color ("Color", Vector) = (1,1,1,1)
		_GlowColor ("Glow Color", Vector) = (1,1,0,1)
		_Opacity ("Opacity", Range(0, 1)) = 1
		_NoisespeedXYNoisepowerZGlowpowerW ("Noise speed XY Noise power Z Glow power W", Vector) = (0.314,0.427,0.001,4)
		_MotionVector ("MotionVector", 2D) = "white" {}
		_MainTex ("MainTex", 2D) = "white" {}
		_TilingXY ("Tiling XY", Vector) = (8,8,0,0)
		_MotionAmount ("MotionAmount", Float) = 0.001
		[MaterialToggle] _Usedepth ("Use depth?", Float) = 0
		_Depthpower ("Depth power", Float) = 1
		}
	SubShader {
		Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
		Blend SrcAlpha One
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
				c *= i.color * 2.0;
				return c;
			}
			ENDCG
		}
	}
	FallBack Off
}
