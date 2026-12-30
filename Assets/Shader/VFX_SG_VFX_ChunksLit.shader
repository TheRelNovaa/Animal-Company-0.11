Shader "VFX/SG/VFX_ChunksLit" {
	Properties {
		[HDR] _MainTexColor ("MainTexColor", Color) = (0.5377358,0.5377358,0.5377358,0)
		[NoScaleOffset] _MainTex ("MainTex", 2D) = "white" {}
		[NoScaleOffset] _NormalsTex ("NormalsTex", 2D) = "white" {}
		[NoScaleOffset] _EmissiveTex ("EmissiveTex", 2D) = "white" {}
		_EmissiveTex_Tiling_Offset ("EmissiveTex_Tiling_Offset", Vector) = (1,1,0,0)
		[HDR] _EmissiveTex_Color ("EmissiveTex_Color", Color) = (1,0.7362466,0.5518868,0)
		[HideInInspector] _QueueOffset ("_QueueOffset", Float) = 0
		[HideInInspector] _QueueControl ("_QueueControl", Float) = -1
		[HideInInspector] [NoScaleOffset] unity_Lightmaps ("unity_Lightmaps", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_LightmapsInd ("unity_LightmapsInd", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_ShadowMasks ("unity_ShadowMasks", 2DArray) = "" {}
		[HideInInspector] _BUILTIN_QueueOffset ("Float", Float) = 0
		[HideInInspector] _BUILTIN_QueueControl ("Float", Float) = -1
	}
	SubShader {
		Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "UniversalMaterialType" = "Lit" "Queue" = "Geometry" }
		Cull Back

		Pass
		{
			Name "Universal Forward"
			Tags { "LightMode" = "UniversalForward" }
			Blend One Zero
			ZTest LEqual
			ZWrite On

			HLSLPROGRAM
			#define CHUNKS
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
			float4 _MainTexColor;
			float4 _EmissiveTex_Tiling_Offset;
			float4 _EmissiveTex_Color;
			float _BUILTIN_QueueOffset;
			float _BUILTIN_QueueControl;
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

			// uv1.x (particle custom data) = glow
			void Surface(Varyings input, inout SurfaceData surface, inout float3 normalWS)
			{
				surface.albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv0).rgb * _MainTexColor.rgb;
				surface.smoothness = 0.5;
				float2 emissiveUV = input.uv0 * _EmissiveTex_Tiling_Offset.xy + _EmissiveTex_Tiling_Offset.zw;
				surface.emission = SAMPLE_TEXTURE2D(_EmissiveTex, sampler_EmissiveTex, emissiveUV).rgb * input.glow * _EmissiveTex_Color.rgb;
				normalWS = ChunkNormal(input);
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
			Name "DepthOnly"
			Tags { "LightMode" = "DepthOnly" }
			Blend One Zero
			ZTest LEqual
			ZWrite On
			ColorMask R

			HLSLPROGRAM
			#define CHUNKS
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
			float4 _MainTexColor;
			float4 _EmissiveTex_Tiling_Offset;
			float4 _EmissiveTex_Color;
			float _BUILTIN_QueueOffset;
			float _BUILTIN_QueueControl;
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
				return input.positionCS.z;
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
			#define CHUNKS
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
			float4 _MainTexColor;
			float4 _EmissiveTex_Tiling_Offset;
			float4 _EmissiveTex_Color;
			float _BUILTIN_QueueOffset;
			float _BUILTIN_QueueControl;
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
				return float4(ChunkNormal(input), 0.0);
			}
			ENDHLSL
		}
	}
	CustomEditor "UnityEditor.ShaderGraph.GenericShaderGraphMaterialGUI"
	Fallback "Hidden/Shader Graph/FallbackError"
}
