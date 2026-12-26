Shader "Game/Nitro Flame" {
	Properties {
		_ColorPunta ("Tip Color", Vector) = (0.15,0.45,1,1)
		_ColorBase ("Start Color", Vector) = (0.75,0.95,1,1)
		_MainTex ("Noise", 2D) = "white" {}
		_Brightness ("Brightness", Range(0.5, 4)) = 1.8
		[Header(Settings)] _ScrollSpeed ("Fire Speed (X=U, Y=V)", Vector) = (0,-3,0,0)
		_TotalLength ("Fire Length (mesh length)", Float) = 2.6
		_FadeOutSmoothness ("Fire Fade Length", Range(0.001, 10)) = 1.2
		_EdgeSoftness ("Soft Edges (bigger = thinner core)", Range(0.5, 4)) = 1.5
		_BreakUp ("Break Up Into Cloud (0-1)", Range(0, 1)) = 1
		[Header(Wobble)] [Toggle(USE_DISTORTION)] _UseDistortion ("Enable Wobble", Float) = 1
		_WiggleStartPct ("Wobble Starts At (0-1)", Range(0, 1)) = 0.3
		_WiggleForceX ("Wobble Force X", Float) = 0.02
		_WiggleForceY ("Wobble Force Y", Float) = 0.03
		_WiggleWaveLength ("Wobble Waves", Float) = 3
		_WiggleSpeedMultiplier ("Wobble Speed", Float) = 4
		[Header(Grow)] _Cutoff ("Flame Shown (0 = none, 1 = full)", Range(0, 1)) = 1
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
  float4 _ScrollSpeed;
			float4 _MainTex_ST;
			struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
			struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
			v2f vert(appdata v) {
				v2f o; o.pos = UnityObjectToClipPos(v.vertex);
				o.uv = TRANSFORM_TEX(v.uv, _MainTex);
				o.color = v.color; return o;
			}
			fixed4 frag(v2f i) : SV_Target {
				float2 uv = i.uv; uv.y += _Time.y * _ScrollSpeed.y;
				fixed4 c = tex2D(_MainTex, uv);
				
				c *= i.color * 2.0;
				return c;
			}
			ENDCG
		}
	}
	FallBack Off
}
