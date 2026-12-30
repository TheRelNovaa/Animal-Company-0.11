Shader "Shader Graphs/TerminalUIMesh" {
	Properties {
		_ColorFront ("ColorFront", Color) = (0.2862745,1,0.4431373,0)
		[HDR] _ColorFresnel ("ColorFresnel", Color) = (0.397,1,0.5295275,0)
		_Alpha ("Alpha", Float) = 1
		[HideInInspector] _QueueOffset ("_QueueOffset", Float) = 0
		[HideInInspector] _QueueControl ("_QueueControl", Float) = -1
		[HideInInspector] [NoScaleOffset] unity_Lightmaps ("unity_Lightmaps", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_LightmapsInd ("unity_LightmapsInd", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_ShadowMasks ("unity_ShadowMasks", 2DArray) = "" {}
	}
	SubShader {
		Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "UniversalMaterialType" = "Unlit" "Queue" = "Transparent" "DisableBatching" = "False" }
		Cull Back

		HLSLINCLUDE
		#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
		CBUFFER_START(UnityPerMaterial)
			float4 _ColorFront;
			float4 _ColorFresnel;
			float _Alpha;
		CBUFFER_END
		ENDHLSL

		Pass
		{
			Name "Universal Forward"
			Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
			ZWrite Off

			HLSLPROGRAM
			#pragma target 3.5
			#pragma multi_compile_instancing
			#pragma vertex Vert
			#pragma fragment Frag

			struct Attributes
			{
				float3 positionOS : POSITION;
				float3 normalOS : NORMAL;
				UNITY_VERTEX_INPUT_INSTANCE_ID
			};

			struct Varyings
			{
				float4 positionCS : SV_POSITION;
				float3 normalWS : TEXCOORD0;
				UNITY_VERTEX_OUTPUT_STEREO
			};

			Varyings Vert(Attributes input)
			{
				Varyings output = (Varyings)0;
				UNITY_SETUP_INSTANCE_ID(input);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
				output.positionCS = TransformObjectToHClip(input.positionOS);
				output.normalWS = TransformObjectToWorldNormal(input.normalOS);
				return output;
			}

			float4 Frag(Varyings input) : SV_Target
			{
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
				// the camera's own direction, not the direction to the pixel
				float3 cameraBack = UNITY_MATRIX_I_V._m02_m12_m22;
				float fresnel = 1.0 - dot(normalize(input.normalWS), cameraBack);

				// overlay blend
				float4 screen = 1.0 - 2.0 * (1.0 - _ColorFront) * (1.0 - _ColorFresnel);
				float4 multiply = 2.0 * _ColorFront * _ColorFresnel;
				float4 useMultiply = step(_ColorFront, 0.5);
				float4 overlay = multiply * useMultiply + (1.0 - useMultiply) * screen;
				float4 color = lerp(_ColorFront, overlay, fresnel);
				color.a *= _Alpha;
				return color;
			}
			ENDHLSL
		}

		Pass
		{
			Name "DepthNormalsOnly"
			Tags { "LightMode" = "DepthNormalsOnly" }
			Blend One Zero
			ZWrite On

			HLSLPROGRAM
			#pragma target 3.5
			#pragma multi_compile_instancing
			#pragma vertex DepthNormalsVert
			#pragma fragment DepthNormalsFrag

			struct NormalAttributes
			{
				float3 positionOS : POSITION;
				float3 normalOS : NORMAL;
				UNITY_VERTEX_INPUT_INSTANCE_ID
			};

			struct NormalVaryings
			{
				float4 positionCS : SV_POSITION;
				float3 normalWS : TEXCOORD0;
				UNITY_VERTEX_OUTPUT_STEREO
			};

			NormalVaryings DepthNormalsVert(NormalAttributes input)
			{
				NormalVaryings output = (NormalVaryings)0;
				UNITY_SETUP_INSTANCE_ID(input);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
				output.positionCS = TransformObjectToHClip(input.positionOS);
				output.normalWS = TransformObjectToWorldNormal(input.normalOS);
				return output;
			}

			float4 DepthNormalsFrag(NormalVaryings input) : SV_Target
			{
				return float4(normalize(input.normalWS), 0.0);
			}
			ENDHLSL
		}
	}
	Fallback "Hidden/Shader Graph/FallbackError"
}
