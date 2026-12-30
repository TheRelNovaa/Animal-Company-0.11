Shader "VFX/SG/VFX_Uber_AlphaTwoside" {
	Properties {
		[ToggleUI] Boolean_USE_DotBlend ("USE_DotBlend", Float) = 0
		_00_DotScale ("00_DotScale", Float) = 120
		_00_DotBlendSpeed ("00_DotBlendSpeed", Float) = 0.25
		_00_CellDensity ("00_CellDensity", Float) = 2
		[ToggleUI] Boolean_Toggle_USE_Refine ("Toggle_USE_Refine", Float) = 0
		_01_Refine ("01_Refine", Vector) = (1,1,1,1)
		_01_MainTex_Saturation ("01_MainTex_Saturation", Range(0, 1)) = 1
		_01_MainTexIntensity ("01_MainTexIntensity", Float) = 1
		[HDR] _01_MainTexColor ("01_MainTexColor", Color) = (1,1,1,0)
		_01_MainTexPower ("01_MainTexPower", Float) = 1
		_01_MainTexAlphaADD ("01_MainTexAlphaADD", Float) = 0
		_HueShift ("01_MainTexHueShift", Float) = 0
		[NoScaleOffset] _01_MainTex ("01_MainTex", 2D) = "white" {}
		_01_MainTex_Tiling_Offset ("01_MainTex_Tiling_Offset", Vector) = (1,1,0,0)
		[ToggleUI] Boolean_ALPHA_Depthfade ("ALPHA_USEAlphaDepthfade", Float) = 0
		_ALPHA_Depthfade ("ALPHA_Depthfade", Float) = 5
		[ToggleUI] Boolean_USE_FadeBaseOnViewAngle ("USE_FadeBaseOnViewAngle", Float) = 0
		_ALPHA_FadeBasedOnViewAngle ("ALPHA_FadeBasedOnViewAngle", Float) = 0.5
		_FadeBasedOnViewAngleIntensity ("FadeBasedOnViewAngleIntensity", Float) = 1
		Vector1_581da4ffc3484f5680b823a5f6616fee ("ALPHA_InversFade", Range(0, 1)) = 0
		[ToggleUI] Boolean_2a0b3641d8ba4bc8879a9236dd9994a4 ("USE_Twinkle", Float) = 0
		_Twinkle_R_Speed_G_Min_B_MaxA_Mul ("Twinkle_R_Speed_G_Min_B_MaxA_Mul", Vector) = (20,0.5,1,1)
		[ToggleUI] Boolean_USE_DissolveTex ("USE_DissolveTex", Float) = 0
		[NoScaleOffset] _02_DissolveTex ("02_DissolveTex", 2D) = "white" {}
		_02_DissolveTex_Tiling_Offset ("02_DissolveTex_Tiling_Offset", Vector) = (1,1,0,0)
		_02_DissolveSharpness ("02_DissolveSharpness", Float) = 2
		_02_DissolveDebug ("02_DissolveDebug", Float) = 0
		[ToggleUI] Boolean_c3c96277cf8d4f10a132a2a6ad8ecee1 ("USE_MaskTex", Float) = 0
		[NoScaleOffset] _03_MaskTex ("03_MaskTex", 2D) = "white" {}
		_03_MaskTex_Tiling_Offset ("03_MaskTex_Tiling_Offset", Vector) = (1,1,0,0)
		[ToggleUI] Boolean_150eceaa8f7f48908496fc5a47502b1e ("USE_DistortTex", Float) = 0
		[NoScaleOffset] Texture2D_608bcc14a42f4b4e8297ef0864da5f0a ("04_DistortTex", 2D) = "white" {}
		_04_DistortTex_Tiling_Offset ("04_DistortTex_Tiling_Offset", Vector) = (1,1,0,0)
		_04_DistortIntensity ("04_DistortIntensity", Float) = 0.05
		[ToggleUI] Boolean_USE_ColorTexHUE ("USE_ColorTexHUE", Float) = 0
		[NoScaleOffset] _05_ColorTex ("05_ColorTex", 2D) = "white" {}
		_05_ColorTexHUE ("05_ColorTexHUE", Float) = 0
		[ToggleUI] Boolean_USE_VertexOffset ("USE_VertexOffset", Float) = 0
		_06_VertexTexIntensity ("06_VertexTexIntensity", Float) = 0.2
		_06_VertexSpeed ("06_VertexSpeed", Float) = 0.2
		[Toggle] _BOOLEAN_TOGGLE_USE_RGBA_CHOICE ("Toggle_Use_RGBA_Choice", Float) = 0
		[KeywordEnum(R, G, B, A)] _RGBA_CHOICE ("RGBA_Choice", Float) = 0
		[KeywordEnum(Default, Panner, CustomData)] ENUM_01_TOGGLE_USE_UV_CONTROL ("01_Toggle_Use_UV_Control", Float) = 0
		[KeywordEnum(R, G, C, A)] ENUM_02_MASKTEX_CHOICE ("03_MaskTex_Choice", Float) = 0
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
		Cull Off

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
			float Boolean_USE_DotBlend;
			float _00_DotScale;
			float _00_DotBlendSpeed;
			float _00_CellDensity;
			float Boolean_Toggle_USE_Refine;
			float4 _01_Refine;
			float _01_MainTex_Saturation;
			float _01_MainTexIntensity;
			float4 _01_MainTexColor;
			float _01_MainTexPower;
			float _01_MainTexAlphaADD;
			float _HueShift;
			float4 _01_MainTex_Tiling_Offset;
			float Boolean_ALPHA_Depthfade;
			float _ALPHA_Depthfade;
			float Boolean_USE_FadeBaseOnViewAngle;
			float _ALPHA_FadeBasedOnViewAngle;
			float _FadeBasedOnViewAngleIntensity;
			float Vector1_581da4ffc3484f5680b823a5f6616fee;
			float Boolean_2a0b3641d8ba4bc8879a9236dd9994a4;
			float4 _Twinkle_R_Speed_G_Min_B_MaxA_Mul;
			float Boolean_USE_DissolveTex;
			float4 _02_DissolveTex_Tiling_Offset;
			float _02_DissolveSharpness;
			float _02_DissolveDebug;
			float Boolean_c3c96277cf8d4f10a132a2a6ad8ecee1;
			float4 _03_MaskTex_Tiling_Offset;
			float Boolean_150eceaa8f7f48908496fc5a47502b1e;
			float4 _04_DistortTex_Tiling_Offset;
			float _04_DistortIntensity;
			float Boolean_USE_ColorTexHUE;
			float _05_ColorTexHUE;
			float Boolean_USE_VertexOffset;
			float _06_VertexTexIntensity;
			float _06_VertexSpeed;
			float _BOOLEAN_TOGGLE_USE_RGBA_CHOICE;
			float _RGBA_CHOICE;
			float ENUM_01_TOGGLE_USE_UV_CONTROL;
			float ENUM_02_MASKTEX_CHOICE;
			float _BUILTIN_QueueOffset;
			float _BUILTIN_QueueControl;
		CBUFFER_END

			TEXTURE2D(_01_MainTex);
			SAMPLER(sampler_01_MainTex);
			TEXTURE2D(_02_DissolveTex);
			SAMPLER(sampler_02_DissolveTex);
			TEXTURE2D(_03_MaskTex);
			SAMPLER(sampler_03_MaskTex);
			TEXTURE2D(Texture2D_608bcc14a42f4b4e8297ef0864da5f0a); // 04_DistortTex
			SAMPLER(samplerTexture2D_608bcc14a42f4b4e8297ef0864da5f0a);
			TEXTURE2D(_05_ColorTex);
			SAMPLER(sampler_05_ColorTex);

			#define USE_TWINKLE Boolean_2a0b3641d8ba4bc8879a9236dd9994a4
			#define USE_MASK_TEX Boolean_c3c96277cf8d4f10a132a2a6ad8ecee1
			#define USE_DISTORT_TEX Boolean_150eceaa8f7f48908496fc5a47502b1e
			#define ALPHA_INVERSE_FADE Vector1_581da4ffc3484f5680b823a5f6616fee

			float2 GradientDirection(float2 p)
			{
				p = fmod(p, 289.0);
				float x = fmod((34.0 * p.x + 1.0) * p.x, 289.0) + p.y;
				x = fmod((34.0 * x + 1.0) * x, 289.0);
				x = frac(x / 41.0) * 2.0 - 1.0;
				return normalize(float2(x - floor(x + 0.5), abs(x) - 0.5));
			}

			float GradientNoise(float2 p)
			{
				float2 ip = floor(p);
				float2 fp = frac(p);
				float d00 = dot(GradientDirection(ip), fp);
				float d01 = dot(GradientDirection(ip + float2(0, 1)), fp - float2(0, 1));
				float d10 = dot(GradientDirection(ip + float2(1, 0)), fp - float2(1, 0));
				float d11 = dot(GradientDirection(ip + float2(1, 1)), fp - float2(1, 1));
				fp = fp * fp * fp * (fp * (fp * 6.0 - 15.0) + 10.0);
				return lerp(lerp(d00, d01, fp.y), lerp(d10, d11, fp.y), fp.x) + 0.5;
			}

			float3 WobblePosition(Attributes input)
			{
				if (!Boolean_USE_VertexOffset) return input.positionOS;
				float noise = GradientNoise((input.positionOS.xy + _TimeParameters.x * _06_VertexSpeed) * 10.0);
				return input.positionOS + input.normalOS * noise * _06_VertexTexIntensity;
			}
			#define CUSTOM_POSITION WobblePosition

			float2 VoronoiRandom(float2 p, float angle)
			{
				float2 r = frac(sin(float2(dot(p, float2(15.27, 99.41)), dot(p, float2(47.63, 89.98)))));
				return float2(sin(-angle * r.y), cos(-angle * r.x)) * 0.5 + 0.5;
			}

			// x = distance to the nearest cell point, y = value of that cell
			float2 Voronoi(float2 uv, float angle, float density)
			{
				float2 cell = floor(uv * density);
				float2 local = frac(uv * density);
				float3 result = float3(0.0, 0.0, 8.0);
				for (int y = -1; y <= 1; y++)
				{
					for (int x = -1; x <= 1; x++)
					{
						float2 lattice = float2(x, y);
						float2 offset = VoronoiRandom(lattice + cell, angle);
						float d = distance(lattice + offset, local);
						if (d < result.z) result = float3(d, offset.x, d);
					}
				}
				return result.xy;
			}

			// screen space dots, sized by the animated cells
			float Dots(float2 screenUV, float2 uv)
			{
				float2 p = screenUV - 0.5;
				p = float2(dot(p, float2(0.7073882, 0.7068253)), dot(p, float2(-0.7068252, 0.7073882))) + 0.5;
				p = fmod(p, 1.0 / _00_DotScale) * _00_DotScale;
				float2 size = Voronoi(uv, _TimeParameters.x * _00_DotBlendSpeed, _00_CellDensity);
				p = (p * 2.0 - 1.0) / -size;
				p.y *= -1.0;
				float angle = atan2(p.x, p.y);
				float shape = cos(floor(0.5 + angle / TWO_PI) * TWO_PI - angle) * length(p);
				return saturate((1.0 - shape) / fwidth(shape));
			}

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

			// uv1 (particle custom data): z = dissolve, w = color texture hue
			float4 FragUber(Varyings input) : SV_Target
			{
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
				float2 uv = input.uv0.xy;
				float time = _TimeParameters.x;

				float2 mainUV = uv * _01_MainTex_Tiling_Offset.xy + _01_MainTex_Tiling_Offset.zw;
				if (USE_DISTORT_TEX)
				{
					float2 distortUV = uv * _04_DistortTex_Tiling_Offset.xy + time * _04_DistortTex_Tiling_Offset.zw;
					mainUV += _04_DistortIntensity * SAMPLE_TEXTURE2D(Texture2D_608bcc14a42f4b4e8297ef0864da5f0a, samplerTexture2D_608bcc14a42f4b4e8297ef0864da5f0a, distortUV).r;
				}
				float4 main = SAMPLE_TEXTURE2D(_01_MainTex, sampler_01_MainTex, mainUV);

				float3 color = pow(abs(main.rgb), _01_MainTexPower) + _01_MainTexAlphaADD;
				if (Boolean_Toggle_USE_Refine)
				{
					color = lerp(pow(abs(color), _01_Refine.x) * _01_Refine.y, color * _01_Refine.z, _01_Refine.w);
				}
				color = HueShift(color, _HueShift);
				if (USE_TWINKLE)
				{
					float twinkle = sin(time * _Twinkle_R_Speed_G_Min_B_MaxA_Mul.x);
					twinkle = min(max(twinkle * twinkle, _Twinkle_R_Speed_G_Min_B_MaxA_Mul.y), _Twinkle_R_Speed_G_Min_B_MaxA_Mul.z);
					color *= twinkle * _Twinkle_R_Speed_G_Min_B_MaxA_Mul.w;
				}
				color = Saturation(color, _01_MainTex_Saturation) * _01_MainTexColor.rgb * _01_MainTexIntensity;
				if (Boolean_USE_ColorTexHUE)
				{
					color *= HueShift(SAMPLE_TEXTURE2D(_05_ColorTex, sampler_05_ColorTex, uv).rgb, input.uv1.w + _05_ColorTexHUE);
				}
				color *= input.color.rgb;
				if (Boolean_USE_DotBlend)
				{
					color -= Dots(ScreenUV(input.positionCS), uv);
				}

				float alpha = main.a;
				if (Boolean_USE_DissolveTex)
				{
					float2 dissolveUV = uv * _02_DissolveTex_Tiling_Offset.xy + time * _02_DissolveTex_Tiling_Offset.zw;
					float dissolve = SAMPLE_TEXTURE2D(_02_DissolveTex, sampler_02_DissolveTex, dissolveUV).r;
					alpha *= saturate(dissolve * _02_DissolveSharpness + input.uv1.z + _02_DissolveDebug);
				}
				if (USE_MASK_TEX)
				{
					float2 maskUV = uv * _03_MaskTex_Tiling_Offset.xy + time * _03_MaskTex_Tiling_Offset.zw;
					alpha *= SAMPLE_TEXTURE2D(_03_MaskTex, sampler_03_MaskTex, maskUV).r;
				}
				alpha = pow(abs(alpha), _01_MainTexPower) + _01_MainTexAlphaADD;
				if (Boolean_USE_FadeBaseOnViewAngle)
				{
					float3 viewDirection = GetWorldSpaceNormalizeViewDir(input.positionWS);
					float edge = pow(1.0 - saturate(dot(normalize(input.normalWS), viewDirection)), _ALPHA_FadeBasedOnViewAngle);
					edge *= _FadeBasedOnViewAngleIntensity;
					alpha *= lerp(1.0 - edge, edge, ALPHA_INVERSE_FADE);
				}
				alpha *= input.color.a;
				if (Boolean_ALPHA_Depthfade)
				{
					alpha *= DepthFade(input.positionCS, input.positionWS, _ALPHA_Depthfade);
				}
				return float4(color, saturate(alpha));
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
			#pragma vertex Vert
			#pragma fragment FragUber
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
