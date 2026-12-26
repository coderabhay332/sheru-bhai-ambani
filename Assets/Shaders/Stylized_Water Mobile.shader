Shader "Stylized/Water Mobile" {
	Properties {
		[Header(Densities)] _DistanceDensity ("Distance", Range(0, 1)) = 0.1
		_Clarity ("Clarity (see-through looking down)", Range(0, 1)) = 0.5
		[Header(Waves)] [NoScaleOffset] _WaveNormalMap ("Normal Map", 2D) = "bump" {}
		_WaveNormalScale ("Scale", Float) = 10
		_WaveNormalSpeed ("Speed", Float) = 1
		[Header(Base Color)] [HDR] _ShallowColor ("Shallow", Vector) = (0.44,0.95,0.36,1)
		[HDR] _DeepColor ("Deep", Vector) = (0,0.05,0.19,1)
		[HDR] _FarColor ("Far", Vector) = (0.04,0.27,0.75,1)
		[Header(Foam)] _FoamContribution ("Contribution", Range(0, 1)) = 1
		[NoScaleOffset] _FoamTexture ("Texture", 2D) = "black" {}
		_FoamScale ("Scale", Float) = 1
		_FoamSpeed ("Speed", Float) = 1
		_FoamNoiseScale ("Noise Contribution", Range(0, 1)) = 0.5
		[Header(Sparkle)] [NoScaleOffset] _SparklesNormalMap ("Normal Map", 2D) = "bump" {}
		_SparkleScale ("Scale", Float) = 10
		_SparkleSpeed ("Speed", Float) = 0.75
		[HDR] _SparkleColor ("Color", Vector) = (1,1,1,1)
		_SparkleExponent ("Exponent", Float) = 10000
		[Header(Vertex Waves 1)] _Wave1Direction ("Direction", Range(0, 1)) = 0
		_Wave1Amplitude ("Amplitude", Float) = 1
		_Wave1Wavelength ("Wavelength", Float) = 1
		_Wave1Speed ("Speed", Float) = 1
		[Header(Vertex Waves 2)] _Wave2Direction ("Direction", Range(0, 1)) = 0
		_Wave2Amplitude ("Amplitude", Float) = 1
		_Wave2Wavelength ("Wavelength", Float) = 1
		_Wave2Speed ("Speed", Float) = 1
		}
	SubShader {
		Tags { "Queue"="Transparent" "RenderType"="Transparent" }
		CGPROGRAM
		#pragma surface surf Standard alpha:fade
		#pragma target 3.0
		struct Input { float3 worldPos; };
		void surf(Input IN, inout SurfaceOutputStandard o) {
			float w = sin(IN.worldPos.x * 0.7 + _Time.y) * 0.5 + sin(IN.worldPos.z * 0.9 + _Time.y * 1.3) * 0.5;
			o.Albedo = fixed3(0.05,0.3,0.45) + w * 0.03;
			o.Metallic = 0; o.Smoothness = 0.9; o.Alpha = 0.75;
		}
		ENDCG
	}
	FallBack "Diffuse"
}
