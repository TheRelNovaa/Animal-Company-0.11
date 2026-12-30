Shader "Hidden/Scanner Process" {
	Properties {
		_MainTex ("Texture", 2D) = "white" {}
		_Gauss ("Gaussian", Float) = 0.01
	}
	SubShader {
		Cull Off
		ZWrite Off
		ZTest Always

		Pass
		{
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"

			struct appdata
			{
				float4 vertex : POSITION;
				float2 uv : TEXCOORD0;
				UNITY_VERTEX_INPUT_INSTANCE_ID
			};

			struct v2f
			{
				float2 uv : TEXCOORD0;
				float4 vertex : SV_POSITION;
				UNITY_VERTEX_OUTPUT_STEREO
			};

			sampler2D _MainTex;
			float4 _MainTex_TexelSize;
			float _Gauss;

			v2f vert(appdata v)
			{
				v2f o;
				UNITY_SETUP_INSTANCE_ID(v);
				UNITY_INITIALIZE_OUTPUT(v2f, o);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
				o.vertex = UnityObjectToClipPos(v.vertex);
				o.uv = v.uv;
				return o;
			}

			// offset, weight: 68 samples around the pixel, weight = exp(-r^2 / 50)
			static const int SAMPLE_COUNT = 68;
			static const float2 offsets[SAMPLE_COUNT] =
			{
				float2(0, 1), float2(0, -1), float2(0, 2), float2(0, -2), float2(0, 3), float2(0, -3), float2(0, 4), float2(0, -4),
				float2(1, 0), float2(-1, 0), float2(1, 1), float2(-1, 1), float2(1, -1), float2(-1, -1), float2(1, 2), float2(-1, 2),
				float2(1, -2), float2(-1, -2), float2(1, 3), float2(-1, 3), float2(1, -3), float2(-1, -3), float2(1, 4), float2(-1, 4),
				float2(1, -4), float2(-1, -4), float2(2, 0), float2(-2, 0), float2(2, 1), float2(-2, 1), float2(2, -1), float2(-2, -1),
				float2(2, 2), float2(-2, 2), float2(2, -2), float2(-2, -2), float2(2, 3), float2(-2, 3), float2(2, -3), float2(-2, -3),
				float2(2, 4), float2(-2, 4), float2(2, -4), float2(-2, -4), float2(3, 0), float2(-3, 0), float2(3, 1), float2(-3, 1),
				float2(3, -1), float2(-3, -1), float2(3, 2), float2(-3, 2), float2(3, -2), float2(-3, -2), float2(3, 3), float2(-3, 3),
				float2(3, -3), float2(-3, -3), float2(4, 0), float2(-4, 0), float2(4, 1), float2(-4, 1), float2(4, -1), float2(-4, -1),
				float2(4, 2), float2(-4, 2), float2(4, -2), float2(-4, -2)
			};

			float4 frag(v2f i) : SV_Target
			{
				float4 center = tex2D(_MainTex, i.uv);
				float4 sum = center;
				float4 weights = 1.0;
				for (int k = 0; k < SAMPLE_COUNT; k++)
				{
					float2 uv = _MainTex_TexelSize.xy * offsets[k] + i.uv;
					float4 color = tex2Dlod(_MainTex, float4(uv, 0, 0));
					// anything visible, and the moving scan lines, turn green
					float scan = uv.y * 20.0 + _Time.y * 3.0;
					scan = fmod(scan, 1.0);
					if (any(color > 0.0) || scan < 0.07)
					{
						color.rgb = float3(0.0, 1.0, 0.0);
					}
					float4 difference = color - center;
					float4 range = exp(-(difference * difference) / (2.0 * _Gauss * _Gauss)) / (2.5066 * _Gauss);
					float4 weight = range * exp(-dot(offsets[k], offsets[k]) / 50.0);
					sum += weight * color;
					weights += weight;
				}
				return sum / weights;
			}
			ENDCG
		}
	}
}
