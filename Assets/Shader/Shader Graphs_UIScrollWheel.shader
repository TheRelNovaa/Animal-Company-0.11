Shader "Shader Graphs/UIScrollWheel" {
	Properties {
		_Tiling ("Tiling", Vector) = (4,1,0,0)
		[NoScaleOffset] _Texture ("Texture", 2D) = "white" {}
		_Color ("Color", Color) = (0,0,0,0)
		_Edge ("Edge", Float) = 0.003
		_Alpha ("Alpha", Float) = 1
		[HideInInspector] _QueueOffset ("_QueueOffset", Float) = 0
		[HideInInspector] _QueueControl ("_QueueControl", Float) = -1
		[HideInInspector] [NoScaleOffset] unity_Lightmaps ("unity_Lightmaps", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_LightmapsInd ("unity_LightmapsInd", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_ShadowMasks ("unity_ShadowMasks", 2DArray) = "" {}
	}
	SubShader {
		Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "UniversalMaterialType" = "Unlit" "Queue" = "Transparent" "DisableBatching" = "False" }
		Cull Off

		HLSLINCLUDE
		#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
		#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

		TEXTURE2D(_Texture);
		SAMPLER(sampler_Texture);
		CBUFFER_START(UnityPerMaterial)
			float2 _Tiling;
			float4 _Color;
			float _Edge;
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
				float4 uv : TEXCOORD0;
				UNITY_VERTEX_INPUT_INSTANCE_ID
			};

			struct Varyings
			{
				float4 positionCS : SV_POSITION;
				float4 uv : TEXCOORD0;
				float3 positionWS : TEXCOORD1;
				UNITY_VERTEX_OUTPUT_STEREO
			};

			Varyings Vert(Attributes input)
			{
				Varyings output = (Varyings)0;
				UNITY_SETUP_INSTANCE_ID(input);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
				output.positionWS = TransformObjectToWorld(input.positionOS);
				output.positionCS = TransformWorldToHClip(output.positionWS);
				output.uv = input.uv;
				return output;
			}

			float4 Frag(Varyings input) : SV_Target
			{
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
				float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
				float sceneDepth = SampleSceneDepth(screenUV);
				float4 positionCS = TransformWorldToHClip(input.positionWS);

				// fade out where the wheel touches the scene behind it
				float fade = smoothstep(0.0, 1.0, saturate((positionCS.z / positionCS.w - sceneDepth) / _Edge));
				float alpha = SAMPLE_TEXTURE2D(_Texture, sampler_Texture, input.uv.xy * _Tiling.xy).a;
				return float4(_Color.rgb, fade * alpha * _Alpha);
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
