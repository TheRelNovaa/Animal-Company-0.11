Shader "Fusion/Fusion Stats Graph" {
	Properties {
		_BaseColor ("Base Color", Color) = (0,1,0,1)
		_AverageColor ("Average Color", Color) = (1,1,1,0)
		_Threshold1Color ("Threshold 1 Color", Color) = (1,1,0,1)
		_Threshold2Color ("Threshold 2 Color", Color) = (1,0.5,0,1)
		_Threshold3Color ("Threshold 3 Color", Color) = (1,0,0,1)
		_FadeColorIntensity ("Fade Color Intensity", Float) = 1
		_PointsThickness ("Points Thickness", Float) = 1
		_LinesThickness ("Lines Thickness", Float) = 1
		_SideFalloff ("Side Falloff", Float) = 1
	}
	SubShader {
		Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True" }
		Cull Off
		Lighting Off
		ZWrite Off
		ZTest Off
		Blend One OneMinusSrcAlpha

		Pass
		{
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"

			struct appdata
			{
				float4 vertex : POSITION;
				float4 color : COLOR;
				float2 uv : TEXCOORD0;
				UNITY_VERTEX_INPUT_INSTANCE_ID
			};

			struct v2f
			{
				float4 vertex : SV_POSITION;
				float4 color : COLOR;
				float2 uv : TEXCOORD0;
				UNITY_VERTEX_OUTPUT_STEREO
			};

			float4 _BaseColor;
			float4 _AverageColor;
			float4 _Threshold1Color;
			float4 _Threshold2Color;
			float4 _Threshold3Color;
			float _Threshold1;
			float _Threshold2;
			float _Threshold3;
			float _FadeColorIntensity;
			float _PointsThickness;
			float _LinesThickness;
			float _SideFalloff;
			float _Values[512];
			float _Samples;
			float _Average;

			v2f vert(appdata v)
			{
				v2f o;
				UNITY_SETUP_INSTANCE_ID(v);
				UNITY_INITIALIZE_OUTPUT(v2f, o);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
				o.vertex = UnityObjectToClipPos(v.vertex);
				o.color = v.color;
				o.uv = v.uv;
				return o;
			}

			float4 frag(v2f i) : SV_Target
			{
				float x = i.uv.x;
				float y = i.uv.y;
				float value = _Values[(uint)floor(x * _Samples)];

				float4 color;
				color.rgb = _BaseColor.rgb;
				if (_Threshold1 > 0 && value >= _Threshold1) color.rgb = _Threshold1Color.rgb;
				if (_Threshold2 > 0 && value >= _Threshold2) color.rgb = _Threshold2Color.rgb;
				if (_Threshold3 > 0 && value >= _Threshold3) color.rgb = _Threshold3Color.rgb;
				color.a = y < value - _PointsThickness * 0.01 ? y * _FadeColorIntensity : 1.0;
				if (value < y) color.a = 0.0;

				if (_LinesThickness > 0)
				{
					float thickness = _LinesThickness * 0.01;
					if (_AverageColor.a > 0 && y < _Average && y > _Average - thickness) color = _AverageColor;
					if (_Threshold1Color.a > 0 && y < _Threshold1 && y > _Threshold1 - thickness) color = _Threshold1Color;
					if (_Threshold2Color.a > 0 && y < _Threshold2 && y > _Threshold2 - thickness) color = _Threshold2Color;
					if (_Threshold3Color.a > 0 && y < _Threshold3 && y > _Threshold3 - thickness) color = _Threshold3Color;
				}

				if (_SideFalloff > 0)
				{
					float falloff = _SideFalloff * 0.01;
					float alpha = color.a;
					if (x > 1.0 - falloff) alpha = color.a * ((1.0 - x) / falloff);
					if (x < falloff) alpha = color.a * (1.0 - (falloff - x) / falloff);
					color.a = alpha;
				}

				color.rgb *= color.a;
				return color;
			}
			ENDCG
		}
	}
}
