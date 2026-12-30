Shader "LensFlare" {
	Properties {
		[Header(Color)] [Space(5)] _BaseColor ("Base color", Color) = (1,1,1,1)
		_BaseMap ("Texture", 2D) = "white" {}
		_Brightness ("Brightness", Float) = 1
		_Opacity ("Opacity", Range(0, 1)) = 1
		[Header(LensFlare)] [Space(5)] _LensFlareFalloffDistance ("Falloff Distance", Float) = 5
		[Header(Rendering)] [Space(5)] [Tooltip(Changes the depth value. Negative values are closer to the camera)] _Offset ("Offset", Float) = 0
		[Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull Mode", Float) = 2
		[Enum(Off, 0, On, 1)] _ZWrite ("ZWrite", Float) = 1
		[Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 4
		[Enum(None, 0, Alpha, 1, Red, 8, Green, 4, Blue, 2, RGB, 14, RGBA, 15)] _ColorMask ("Color Mask", Float) = 14
		[Header(Stencil)] [Space(5)] [EightBit] _Stencil ("Stencil ID", Float) = 0
		[Enum(UnityEngine.Rendering.CompareFunction)] _StencilComp ("Stencil Comparison", Float) = 0
		[Enum(UnityEngine.Rendering.StencilOp)] _StencilOp ("Stencil Operation", Float) = 0
		[Enum(UnityEngine.Rendering.StencilOp)] _StencilFail ("Stencil Fail", Float) = 0
		[Enum(UnityEngine.Rendering.StencilOp)] _StencilZFail ("Stencil ZFail", Float) = 0
		[EightBit] _ReadMask ("ReadMask", Float) = 255
		[EightBit] _WriteMask ("WriteMask", Float) = 255
		[Header(Blending)] [Space(5)] [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Blend mode Source", Float) = 1
		[Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Blend mode Destination", Float) = 0
	}
	SubShader {
		Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }

		Pass
		{
			Blend [_SrcBlend] [_DstBlend]
			ZWrite [_ZWrite]
			ZTest [_ZTest]
			Cull [_Cull]
			ColorMask [_ColorMask]
			Offset [_Offset], [_Offset]
			Stencil
			{
				Ref [_Stencil]
				ReadMask [_ReadMask]
				WriteMask [_WriteMask]
				Comp [_StencilComp]
				Pass [_StencilOp]
				Fail [_StencilFail]
				ZFail [_StencilZFail]
			}

			HLSLPROGRAM
			#pragma target 3.5
			#pragma multi_compile_fog
			#pragma multi_compile_instancing
			#pragma vertex Vert
			#pragma fragment Frag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

			TEXTURE2D(_BaseMap);
			SAMPLER(sampler_BaseMap);
			CBUFFER_START(UnityPerMaterial)
			float4 _BaseMap_ST;
			float4 _BaseColor;
			float _Brightness;
			float _Opacity;
			float _LensFlareFalloffDistance;
		CBUFFER_END

			struct Attributes
			{
				float4 positionOS : POSITION;
				float2 uv : TEXCOORD0;
				UNITY_VERTEX_INPUT_INSTANCE_ID
			};

			struct Varyings
			{
				float4 positionCS : SV_POSITION;
				float2 uv : TEXCOORD0;
				float fogFactor : TEXCOORD1;
				float2 quad : TEXCOORD2;
				float4 screenPos : TEXCOORD3;
				float visibility : TEXCOORD5;
				UNITY_VERTEX_OUTPUT_STEREO
			};

			Varyings Vert(Attributes input)
			{
				Varyings output = (Varyings)0;
				UNITY_SETUP_INSTANCE_ID(input);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

				float3 toCamera = _WorldSpaceCameraPos - UNITY_MATRIX_M._m03_m13_m23;
				float cameraDistance = length(toCamera);
				float distanceFade = 1.0 - saturate(cameraDistance / _LensFlareFalloffDistance);
				float facing = saturate(dot(UNITY_MATRIX_M._m02_m12_m22, toCamera / cameraDistance));
				facing *= facing;
				facing *= facing;
				float visibility = facing * distanceFade;
				if (visibility <= 0.0)
				{
					return output;
				}

				// turn the quad to the camera
				float3 positionOS = mul(input.positionOS, mul(UNITY_MATRIX_V, UNITY_MATRIX_M)).xyz;
				output.positionCS = TransformWorldToHClip(TransformObjectToWorld(positionOS));
				output.screenPos = ComputeScreenPos(output.positionCS);
				output.screenPos.xy /= output.positionCS.w;
				output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
				output.fogFactor = ComputeFogFactor(output.positionCS.z);
				output.quad = positionOS.xy;
				output.visibility = visibility;
				return output;
			}

			float Dither(float2 pixel)
			{
				static const float thresholds[16] =
				{
					1.0 / 17.0, 9.0 / 17.0, 3.0 / 17.0, 11.0 / 17.0,
					13.0 / 17.0, 5.0 / 17.0, 15.0 / 17.0, 7.0 / 17.0,
					4.0 / 17.0, 12.0 / 17.0, 2.0 / 17.0, 10.0 / 17.0,
					16.0 / 17.0, 8.0 / 17.0, 14.0 / 17.0, 6.0 / 17.0
				};
				uint2 cell = uint2(pixel) & 3;
				return thresholds[cell.x * 4 + cell.y];
			}

			float4 Frag(Varyings input) : SV_Target
			{
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
				if (input.visibility <= 0.0)
				{
					discard;
				}
				float alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).r;
				alpha = alpha * saturate(_Opacity) * _Brightness * _BaseColor.a * input.visibility;
				float edge = saturate(1.1 - 4.0 * dot(input.quad, input.quad));
				alpha = alpha * edge - Dither(input.screenPos.xy * _ScreenParams.xy);
				if (alpha <= 0.0)
				{
					discard;
				}
				return float4(MixFog(_BaseColor.rgb, input.fogFactor), alpha);
			}
			ENDHLSL
		}
	}
}
