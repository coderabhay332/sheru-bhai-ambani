Shader "Projector/Light" {
	Properties {
		_Color ("Main Color", Vector) = (1,1,1,1)
		_ShadowTex ("Cookie", 2D) = "" {}
		_FalloffTex ("FallOff", 2D) = "" {}
		_Intensity ("Intensity", Float) = 1
		}
	SubShader {
		Tags { "Queue"="Transparent" }
		Pass {
			ZWrite Off ColorMask RGB Blend DstColor One Offset -1, -1
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"
			float4 _Color; sampler2D _ShadowTex; sampler2D _FalloffTex; float _Intensity;
			float4x4 unity_Projector; float4x4 unity_ProjectorClip;
			struct v2f { float4 uvShadow : TEXCOORD0; float4 uvFalloff : TEXCOORD1; float4 pos : SV_POSITION; };
			v2f vert(float4 vertex : POSITION) {
				v2f o; o.pos = UnityObjectToClipPos(vertex);
				o.uvShadow = mul(unity_Projector, vertex);
				o.uvFalloff = mul(unity_ProjectorClip, vertex);
				return o;
			}
			fixed4 frag(v2f i) : SV_Target {
				fixed4 t = tex2Dproj(_ShadowTex, UNITY_PROJ_COORD(i.uvShadow));
				fixed4 f = tex2Dproj(_FalloffTex, UNITY_PROJ_COORD(i.uvFalloff));
				return t * _Color * f.a * _Intensity;
			}
			ENDCG
		}
	}
}
