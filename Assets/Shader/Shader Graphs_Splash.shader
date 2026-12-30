Shader "Shader Graphs/Splash" {
	Properties {
		_BaseColor ("BaseColor", Color) = (1,1,1,1)
		[NoScaleOffset] _BaseMap ("BaseMap", 2D) = "white" {}
		[KeywordEnum(R, G, B)] _CHANNEL ("Channel", Float) = 0
		_Cutoff ("Cutoff", Range(0, 1)) = 0.5
		[HideInInspector] _QueueOffset ("_QueueOffset", Float) = 0
		[HideInInspector] _QueueControl ("_QueueControl", Float) = -1
		[HideInInspector] [NoScaleOffset] unity_Lightmaps ("unity_Lightmaps", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_LightmapsInd ("unity_LightmapsInd", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_ShadowMasks ("unity_ShadowMasks", 2DArray) = "" {}
	}
	SubShader {
		Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "UniversalMaterialType" = "Lit" "Queue" = "AlphaTest" }
		Cull Back

		Pass
		{
			Name "Universal Forward"
			Tags { "LightMode" = "UniversalForward" }
			Blend One Zero
			ZTest LEqual
			ZWrite Off
			AlphaToMask On

			HLSLPROGRAM
			#pragma shader_feature_local_fragment _CHANNEL_R _CHANNEL_G _CHANNEL_B
			#define _ALPHATEST_ON 1
			#pragma target 3.5
			#pragma multi_compile_fog
			#pragma multi_compile_instancing
			#pragma multi_compile _ LIGHTMAP_ON
			#pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
			#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
			#pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
			#pragma multi_compile_fragment _ _LIGHT_LAYERS
			#pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
			#pragma multi_compile_fragment _ _SHADOWS_SOFT
			#pragma vertex Vert
			#pragma fragment Frag
			#define _FOG_FRAGMENT 1
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

			CBUFFER_START(UnityPerMaterial)
			float4 _BaseColor;
			float _Cutoff;
			float _CHANNEL;
		CBUFFER_END

			struct Attributes
			{
				float3 positionOS : POSITION;
				float3 normalOS : NORMAL;
				float4 tangentOS : TANGENT;
				float2 uv0 : TEXCOORD0;
				float2 uv1 : TEXCOORD1;
				UNITY_VERTEX_INPUT_INSTANCE_ID
			};

			struct Varyings
			{
				float4 positionCS : SV_POSITION;
				float2 uv0 : TEXCOORD0;
				float glow : TEXCOORD1;
				float3 positionWS : TEXCOORD2;
				float3 normalWS : TEXCOORD3;
				float4 tangentWS : TEXCOORD4;
				DECLARE_LIGHTMAP_OR_SH(staticLightmapUV, vertexSH, 5);
				UNITY_VERTEX_INPUT_INSTANCE_ID
				UNITY_VERTEX_OUTPUT_STEREO
			};

			Varyings Vert(Attributes input)
			{
				Varyings output = (Varyings)0;
				UNITY_SETUP_INSTANCE_ID(input);
				UNITY_TRANSFER_INSTANCE_ID(input, output);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
				output.positionWS = TransformObjectToWorld(input.positionOS);
				output.positionCS = TransformWorldToHClip(output.positionWS);
				output.normalWS = TransformObjectToWorldNormal(input.normalOS);
				output.tangentWS = float4(TransformObjectToWorldDir(input.tangentOS.xyz), input.tangentOS.w);
				output.uv0 = input.uv0;
				output.glow = input.uv1.x;
				OUTPUT_LIGHTMAP_UV(input.uv1, unity_LightmapST, output.staticLightmapUV);
				OUTPUT_SH(output.normalWS, output.vertexSH);
				return output;
			}

			#ifdef CHUNKS
			TEXTURE2D(_MainTex);
			SAMPLER(sampler_MainTex);
			TEXTURE2D(_NormalsTex);
			SAMPLER(sampler_NormalsTex);
			TEXTURE2D(_EmissiveTex);
			SAMPLER(sampler_EmissiveTex);

			// the original uses the texture value as it is, without unpacking it
			float3 ChunkNormal(Varyings input)
			{
				float3 normalTS = SAMPLE_TEXTURE2D(_NormalsTex, sampler_NormalsTex, input.uv0).rgb;
				float sign = (input.tangentWS.w > 0.0 ? 1.0 : -1.0) * GetOddNegativeScale();
				float3 bitangentWS = sign * cross(input.normalWS, input.tangentWS.xyz);
				return normalize(mul(normalTS, float3x3(input.tangentWS.xyz, bitangentWS, input.normalWS)));
			}
			#else
			TEXTURE2D(_BaseMap);
			SAMPLER(sampler_BaseMap);

			float Splash(float2 uv)
			{
				float4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
				#if defined(_CHANNEL_G)
				return tex.g;
				#elif defined(_CHANNEL_B)
				return tex.b;
				#else
				return tex.r;
				#endif
			}
			#endif

			void Surface(Varyings input, inout SurfaceData surface, inout float3 normalWS)
			{
				surface.albedo = _BaseColor.rgb;
				surface.alpha = AlphaDiscard(Splash(input.uv0), _Cutoff);
			}

			float4 Frag(Varyings input) : SV_Target
			{
				UNITY_SETUP_INSTANCE_ID(input);
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

				SurfaceData surface = (SurfaceData)0;
				surface.occlusion = 1.0;
				surface.alpha = 1.0;
				surface.normalTS = float3(0.0, 0.0, 1.0);
				float3 normalWS = normalize(input.normalWS);
				Surface(input, surface, normalWS);

				InputData inputData = (InputData)0;
				inputData.positionWS = input.positionWS;
				inputData.positionCS = input.positionCS;
				inputData.normalWS = normalWS;
				inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
				inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
				inputData.fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), 0.0);
				inputData.bakedGI = SAMPLE_GI(input.staticLightmapUV, input.vertexSH, normalWS);
				inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
				inputData.shadowMask = SAMPLE_SHADOWMASK(input.staticLightmapUV);

				float4 color = UniversalFragmentPBR(inputData, surface);
				color.rgb = MixFog(color.rgb, inputData.fogCoord);
				color.a = OutputAlpha(color.a, false);
				return color;
			}
			ENDHLSL
		}

		Pass
		{
			Name "DepthNormals"
			Tags { "LightMode" = "DepthNormals" }
			Blend One Zero
			ZTest LEqual
			ZWrite On

			HLSLPROGRAM
			#pragma shader_feature_local_fragment _CHANNEL_R _CHANNEL_G _CHANNEL_B
			#pragma target 3.5
			#pragma multi_compile_fog
			#pragma multi_compile_instancing
			#pragma multi_compile _ LIGHTMAP_ON
			#pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
			#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
			#pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
			#pragma multi_compile_fragment _ _LIGHT_LAYERS
			#pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
			#pragma multi_compile_fragment _ _SHADOWS_SOFT
			#pragma vertex Vert
			#pragma fragment Frag
			#define _FOG_FRAGMENT 1
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

			CBUFFER_START(UnityPerMaterial)
			float4 _BaseColor;
			float _Cutoff;
			float _CHANNEL;
		CBUFFER_END

			struct Attributes
			{
				float3 positionOS : POSITION;
				float3 normalOS : NORMAL;
				float4 tangentOS : TANGENT;
				float2 uv0 : TEXCOORD0;
				float2 uv1 : TEXCOORD1;
				UNITY_VERTEX_INPUT_INSTANCE_ID
			};

			struct Varyings
			{
				float4 positionCS : SV_POSITION;
				float2 uv0 : TEXCOORD0;
				float glow : TEXCOORD1;
				float3 positionWS : TEXCOORD2;
				float3 normalWS : TEXCOORD3;
				float4 tangentWS : TEXCOORD4;
				DECLARE_LIGHTMAP_OR_SH(staticLightmapUV, vertexSH, 5);
				UNITY_VERTEX_INPUT_INSTANCE_ID
				UNITY_VERTEX_OUTPUT_STEREO
			};

			Varyings Vert(Attributes input)
			{
				Varyings output = (Varyings)0;
				UNITY_SETUP_INSTANCE_ID(input);
				UNITY_TRANSFER_INSTANCE_ID(input, output);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
				output.positionWS = TransformObjectToWorld(input.positionOS);
				output.positionCS = TransformWorldToHClip(output.positionWS);
				output.normalWS = TransformObjectToWorldNormal(input.normalOS);
				output.tangentWS = float4(TransformObjectToWorldDir(input.tangentOS.xyz), input.tangentOS.w);
				output.uv0 = input.uv0;
				output.glow = input.uv1.x;
				OUTPUT_LIGHTMAP_UV(input.uv1, unity_LightmapST, output.staticLightmapUV);
				OUTPUT_SH(output.normalWS, output.vertexSH);
				return output;
			}

			#ifdef CHUNKS
			TEXTURE2D(_MainTex);
			SAMPLER(sampler_MainTex);
			TEXTURE2D(_NormalsTex);
			SAMPLER(sampler_NormalsTex);
			TEXTURE2D(_EmissiveTex);
			SAMPLER(sampler_EmissiveTex);

			// the original uses the texture value as it is, without unpacking it
			float3 ChunkNormal(Varyings input)
			{
				float3 normalTS = SAMPLE_TEXTURE2D(_NormalsTex, sampler_NormalsTex, input.uv0).rgb;
				float sign = (input.tangentWS.w > 0.0 ? 1.0 : -1.0) * GetOddNegativeScale();
				float3 bitangentWS = sign * cross(input.normalWS, input.tangentWS.xyz);
				return normalize(mul(normalTS, float3x3(input.tangentWS.xyz, bitangentWS, input.normalWS)));
			}
			#else
			TEXTURE2D(_BaseMap);
			SAMPLER(sampler_BaseMap);

			float Splash(float2 uv)
			{
				float4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
				#if defined(_CHANNEL_G)
				return tex.g;
				#elif defined(_CHANNEL_B)
				return tex.b;
				#else
				return tex.r;
				#endif
			}
			#endif

			float4 Frag(Varyings input) : SV_Target
			{
				clip(Splash(input.uv0) - _Cutoff);
				return float4(normalize(input.normalWS), 0.0);
			}
			ENDHLSL
		}
	}
	CustomEditor "UnityEditor.ShaderGraph.GenericShaderGraphMaterialGUI"
	Fallback "Hidden/Shader Graph/FallbackError"
}
