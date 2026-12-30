Shader "VFX/SG/VFX_AlphaBlend" {
	Properties {
		Vector1_e9d45b1eea6e4a92949287a1ccc91137 ("Saturation", Float) = 1
		[HDR] _01_MainTexColor ("01_MainTexColor", Color) = (1,1,1,1)
		_01_Alpha_Intensity ("01_Alpha_Intensity", Float) = 1
		[NoScaleOffset] _01_MainTex ("01_MainTex", 2D) = "white" {}
		_01_MainTex_Tiling_Offset ("01_MainTex_Tiling_Offset", Vector) = (1,1,0,0)
		[ToggleUI] Boolean_110a8b0713fe4ae98946a2282a6301a6 ("Toggle_Use_DepthFade", Float) = 0
		_DepthFade ("DepthFade", Float) = 1
		[Toggle] BOOLEAN_TOGGLE_USE_RGB_CHOICE ("01_Toggle_Use_RGB_Choice", Float) = 0
		[KeywordEnum(R, G, B, A)] _RGBA_CHOICE ("01_RGBA_Choice", Float) = 0
		[HideInInspector] _QueueOffset ("_QueueOffset", Float) = 0
		[HideInInspector] _QueueControl ("_QueueControl", Float) = -1
		[HideInInspector] [NoScaleOffset] unity_Lightmaps ("unity_Lightmaps", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_LightmapsInd ("unity_LightmapsInd", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_ShadowMasks ("unity_ShadowMasks", 2DArray) = "" {}
		[HideInInspector] _BUILTIN_QueueOffset ("Float", Float) = 0
		[HideInInspector] _BUILTIN_QueueControl ("Float", Float) = -1
	}
	SubShader {
		Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "UniversalMaterialType" = "Unlit" "Queue" = "Transparent" }
		Cull Back

		HLSLINCLUDE
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

			// 0..1 screen position with y up, the way the depth and opaque textures are read
			float2 ScreenUV(float4 positionCS)
			{
				float2 pixel = float2(positionCS.x, _ProjectionParams.x < 0 ? _ScaledScreenParams.y - positionCS.y : positionCS.y);
				float2 uv = pixel / _ScaledScreenParams.xy;
				uv.y = 1.0 - uv.y;
				return uv;
			}

			float DepthFade(float4 positionCS, float3 positionWS, float strength)
			{
				float scene = Linear01Depth(SampleSceneDepth(ScreenUV(positionCS)), _ZBufferParams) * _ProjectionParams.z;
				return saturate((scene - TransformWorldToHClip(positionWS).w) * strength);
			}

			float DitherThreshold(float2 screenUV)
			{
				static const float thresholds[16] =
				{
					1.0 / 17.0, 9.0 / 17.0, 3.0 / 17.0, 11.0 / 17.0,
					13.0 / 17.0, 5.0 / 17.0, 15.0 / 17.0, 7.0 / 17.0,
					4.0 / 17.0, 12.0 / 17.0, 2.0 / 17.0, 10.0 / 17.0,
					16.0 / 17.0, 8.0 / 17.0, 14.0 / 17.0, 6.0 / 17.0
				};
				uint2 pixel = uint2(screenUV * _ScreenParams.xy);
				return thresholds[(pixel.x % 4) * 4 + pixel.y % 4];
			}

			float3 Saturation(float3 color, float amount)
			{
				float luma = dot(color, float3(0.2126729, 0.7151522, 0.0721750));
				return luma + amount * (color - luma);
			}

			float Contrast(float value, float amount)
			{
				float midpoint = 0.2176376;
				return (value - midpoint) * amount + midpoint;
			}

			float3 HueShift(float3 color, float offset)
			{
				float4 K = float4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
				float4 P = lerp(float4(color.bg, K.wz), float4(color.gb, K.xy), step(color.b, color.g));
				float4 Q = lerp(float4(P.xyw, color.r), float4(color.r, P.yzx), step(P.x, color.r));
				float D = Q.x - min(Q.w, Q.y);
				float E = 1e-10;
				float V = D == 0 ? Q.x : Q.x + E;
				float3 hsv = float3(abs(Q.z + (Q.w - Q.y) / (6.0 * D + E)), D / (Q.x + E), V);
				float hue = hsv.x + offset;
				hsv.x = hue < 0 ? hue + 1 : hue > 1 ? hue - 1 : hue;
				float3 rgb = saturate(abs(frac(hsv.xxx + float3(1.0, 2.0 / 3.0, 1.0 / 3.0)) * 6.0 - 3.0) - 1.0);
				return hsv.z * lerp(1.0, rgb, hsv.y);
			}

			struct Attributes
			{
				float3 positionOS : POSITION;
				float3 normalOS : NORMAL;
				float4 uv0 : TEXCOORD0;
				float4 uv1 : TEXCOORD1;
				float4 color : COLOR;
				UNITY_VERTEX_INPUT_INSTANCE_ID
			};

			struct Varyings
			{
				float4 positionCS : SV_POSITION;
				float4 uv0 : TEXCOORD0;
				float4 uv1 : TEXCOORD1;
				float4 color : COLOR;
				float3 positionWS : TEXCOORD2;
				float3 normalWS : TEXCOORD3;
				UNITY_VERTEX_INPUT_INSTANCE_ID
				UNITY_VERTEX_OUTPUT_STEREO
			};

			CBUFFER_START(UnityPerMaterial)
			float Vector1_e9d45b1eea6e4a92949287a1ccc91137;
			float4 _01_MainTexColor;
			float _01_Alpha_Intensity;
			float4 _01_MainTex_Tiling_Offset;
			float Boolean_110a8b0713fe4ae98946a2282a6301a6;
			float _DepthFade;
			float BOOLEAN_TOGGLE_USE_RGB_CHOICE;
			float _RGBA_CHOICE;
			float _BUILTIN_QueueOffset;
			float _BUILTIN_QueueControl;
		CBUFFER_END

			TEXTURE2D(_01_MainTex);
			SAMPLER(sampler_01_MainTex);

			Varyings Vert(Attributes input)
			{
				Varyings output = (Varyings)0;
				UNITY_SETUP_INSTANCE_ID(input);
				UNITY_TRANSFER_INSTANCE_ID(input, output);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
				#ifdef CUSTOM_POSITION
				input.positionOS = CUSTOM_POSITION(input);
				#endif
				output.positionWS = TransformObjectToWorld(input.positionOS);
				output.positionCS = TransformWorldToHClip(output.positionWS);
				output.normalWS = TransformObjectToWorldNormal(input.normalOS);
				output.uv0 = input.uv0;
				output.uv1 = input.uv1;
				output.color = input.color;
				return output;
			}

			float4 FragNormals(Varyings input) : SV_Target
			{
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
				return float4(normalize(input.normalWS), 0.0);
			}

			float4 FragDepth(Varyings input) : SV_Target
			{
				return input.positionCS.z;
			}
			ENDHLSL

		Pass
		{
			Name "Universal Forward"
			Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
			ZTest LEqual
			ZWrite Off

			HLSLPROGRAM
			#pragma target 3.5
			#pragma multi_compile_instancing
			#pragma shader_feature_local_fragment _ BOOLEAN_TOGGLE_USE_RGB_CHOICE_ON
			#pragma shader_feature_local_fragment _RGBA_CHOICE_R _RGBA_CHOICE_G _RGBA_CHOICE_B _RGBA_CHOICE_A
			#pragma vertex Vert
			#pragma fragment Frag

			float4 MainTexture(float2 uv)
			{
				float4 tex = SAMPLE_TEXTURE2D(_01_MainTex, sampler_01_MainTex, uv * _01_MainTex_Tiling_Offset.xy + _01_MainTex_Tiling_Offset.zw);
				#ifdef BOOLEAN_TOGGLE_USE_RGB_CHOICE_ON
					#if defined(_RGBA_CHOICE_R)
					tex = tex.rrrr;
					#elif defined(_RGBA_CHOICE_G)
					tex = tex.gggg;
					#elif defined(_RGBA_CHOICE_B)
					tex = tex.bbbb;
					#else
					tex = tex.aaaa;
					#endif
				#endif
				return float4(Saturation(tex.rgb, Vector1_e9d45b1eea6e4a92949287a1ccc91137), tex.a);
			}

			float4 Frag(Varyings input) : SV_Target
			{
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
				float fade = Boolean_110a8b0713fe4ae98946a2282a6301a6 ? DepthFade(input.positionCS, input.positionWS, _DepthFade) : 1.0;
				float4 color = MainTexture(input.uv0.xy) * _01_MainTexColor * input.color;
				color.a *= _01_Alpha_Intensity * fade;
				return color;
			}
			ENDHLSL
		}

		Pass
		{
			Name "DepthNormalsOnly"
			Tags { "LightMode" = "DepthNormalsOnly" }
			Blend One Zero
			ZTest LEqual
			ZWrite On

			HLSLPROGRAM
			#pragma target 3.5
			#pragma multi_compile_instancing
			#pragma vertex Vert
			#pragma fragment FragNormals
			ENDHLSL
		}
	}
	CustomEditor "UnityEditor.ShaderGraph.GenericShaderGraphMaterialGUI"
	Fallback "Hidden/Shader Graph/FallbackError"
}
