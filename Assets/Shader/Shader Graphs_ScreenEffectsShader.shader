Shader "Shader Graphs/ScreenEffectsShader" {
	Properties {
		_ColorFade ("ColorFade", Color) = (0,0,0,1)
		_OpacityFade ("OpacityFade", Range(0, 1)) = 0
		_ColorHit ("ColorHit", Color) = (0.8588235,0,0,0.6)
		_OpacityHit ("OpacityHit", Range(0, 1)) = 0
		[HideInInspector] [NoScaleOffset] unity_Lightmaps ("unity_Lightmaps", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_LightmapsInd ("unity_LightmapsInd", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_ShadowMasks ("unity_ShadowMasks", 2DArray) = "" {}
	}
	SubShader {
		Tags { "RenderPipeline" = "UniversalPipeline" }
		Cull Off
		Blend Off
		ZTest Off
		ZWrite Off

		HLSLINCLUDE
		#pragma target 3.5
		#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

		TEXTURE2D_X(_BlitTexture);
		CBUFFER_START(FullscreenGlobals)
			float _FlipY;
		CBUFFER_END
		CBUFFER_START(UnityPerMaterial)
			float4 _ColorFade;
			float _OpacityFade;
			float4 _ColorHit;
			float _OpacityHit;
		CBUFFER_END

		struct Attributes
		{
			uint vertexID : SV_VertexID;
			UNITY_VERTEX_INPUT_INSTANCE_ID
		};

		struct Varyings
		{
			float4 positionCS : SV_POSITION;
			float2 uv : TEXCOORD0;
			UNITY_VERTEX_OUTPUT_STEREO
		};

		Varyings FullscreenVert(float4 positionCS)
		{
			Varyings output = (Varyings)0;
			output.positionCS = float4(positionCS.xy, UNITY_NEAR_CLIP_VALUE, 1.0);
			output.uv = positionCS.xy * 0.5 + 0.5;
			output.uv.y = _FlipY < 0.5 ? 1.0 - output.uv.y : output.uv.y;
			return output;
		}

		float4 Frag(Varyings input) : SV_Target
		{
			UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
			uint2 pixel = uint2(input.uv * _ScreenSize.xy);
			float3 color = LOAD_TEXTURE2D_X_LOD(_BlitTexture, pixel, 0).rgb;
			color = lerp(color, color * _ColorFade.rgb, _ColorFade.a * _OpacityFade);
			color = lerp(color, _ColorHit.rgb, _ColorHit.a * _OpacityHit);
			return float4(color, 1.0);
		}
		ENDHLSL

		Pass
		{
			Name "DrawProcedural"
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag

			Varyings Vert(Attributes input)
			{
				UNITY_SETUP_INSTANCE_ID(input);
				Varyings output = FullscreenVert(GetFullScreenTriangleVertexPosition(input.vertexID));
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
				return output;
			}
			ENDHLSL
		}

		Pass
		{
			Name "Blit"
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag

			Varyings Vert(Attributes input)
			{
				UNITY_SETUP_INSTANCE_ID(input);
				float4 positionCS = GetQuadVertexPosition(input.vertexID);
				positionCS.xy = positionCS.xy * 2.0 - 1.0;
				Varyings output = FullscreenVert(positionCS);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
				return output;
			}
			ENDHLSL
		}
	}
	Fallback "Hidden/Shader Graph/FallbackError"
}
