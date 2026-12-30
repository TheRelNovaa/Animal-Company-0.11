Shader "Shader Graphs/RayMesh" {
	Properties {
		_Duration ("Duration", Float) = 0.1
		_Distance ("Distance", Float) = 20
		[HideInInspector] _QueueOffset ("_QueueOffset", Float) = 0
		[HideInInspector] _QueueControl ("_QueueControl", Float) = -1
		[HideInInspector] [NoScaleOffset] unity_Lightmaps ("unity_Lightmaps", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_LightmapsInd ("unity_LightmapsInd", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_ShadowMasks ("unity_ShadowMasks", 2DArray) = "" {}
	}
	SubShader {
		Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "UniversalMaterialType" = "Unlit" "Queue" = "Geometry" }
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
			float _Duration;
			float _Distance;
		CBUFFER_END

			// set per ray from RayMeshController
			UNITY_INSTANCING_BUFFER_START(PerRay)
				UNITY_DEFINE_INSTANCED_PROP(float, _StartTime)
			UNITY_INSTANCING_BUFFER_END(PerRay)

			float Progress()
			{
				return saturate((_TimeParameters.x - UNITY_ACCESS_INSTANCED_PROP(PerRay, _StartTime)) / _Duration);
			}

			// the ray gets longer and thinner over its lifetime
			float3 RayPosition(Attributes input)
			{
				float progress = Progress();
				float width = 0.5 - 0.35 * progress;
				float length = (0.01 + 0.99 * progress) * _Distance;
				return input.positionOS * float3(width, width, length);
			}
			#define CUSTOM_POSITION RayPosition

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
			Blend One Zero
			ZTest LEqual
			ZWrite On

			HLSLPROGRAM
			#pragma target 3.5
			#pragma multi_compile_instancing
			#pragma vertex Vert
			#pragma fragment Frag

			float4 Frag(Varyings input) : SV_Target
			{
				UNITY_SETUP_INSTANCE_ID(input);
				float t = (1.0 - input.uv0.y) * 0.2 + Progress();
				float3 color = float3(1.0, 0.9114317, 0.1933962);
				color = lerp(color, float3(1.0, 0.6399195, 0.0), saturate(t * 3.434388));
				color = lerp(color, float3(1.0, 0.05694371, 0.0), saturate((t - 0.2911727) * 2.361111));
				color = lerp(color, 0.2358491, saturate((t - 0.7147021) * 5.230665));
				color = lerp(color, 0.03773582, saturate((t - 0.9058824) * 10.62501));
				return float4(color, 1.0);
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
			#pragma target 3.5
			#pragma multi_compile_instancing
			#pragma vertex Vert
			#pragma fragment FragDepth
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
