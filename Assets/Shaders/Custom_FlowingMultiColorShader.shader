Shader "Custom/FlowingMultiColorShader" {
	Properties {
		_MainTex ("Texture", 2D) = "white" {}
		_Color1 ("First Color", Vector) = (1,0,0,1)
		_Color2 ("Second Color", Vector) = (0,1,0,1)
		_Color3 ("Third Color", Vector) = (0,0,1,1)
		_FlowSpeed ("Flow Speed", Range(0, 5)) = 0
		}
	SubShader {
		Tags { "RenderType"="Opaque" }
		CGPROGRAM
		#pragma surface surf Lambert
		sampler2D _MainTex;
  float4 _Color1;
  float4 _Color2;
  float4 _Color3;
  float _FlowSpeed;
		struct Input { float2 uv_MainTex; };
		void surf(Input IN, inout SurfaceOutput o) {
			fixed4 t = tex2D(_MainTex, IN.uv_MainTex);
			float p = frac(IN.uv_MainTex.x + _Time.y * _FlowSpeed) * 3.0;
			fixed4 c = p < 1 ? lerp(_Color1, _Color2, p) : (p < 2 ? lerp(_Color2, _Color3, p - 1) : lerp(_Color3, _Color1, p - 2));
			o.Albedo = t.rgb * c.rgb; o.Alpha = 1;
		}
		ENDCG
	}
	FallBack "Diffuse"
}
