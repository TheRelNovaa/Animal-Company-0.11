Shader "AnimalCompany/Monster/RedGreenLight" {
	Properties {
		[Header(Test)] [Space(5)] _TestSlider ("Test Slider", Range(0, 1)) = 0.5
		_TestValue ("Test Value", Float) = 1
		[Header(Surface)] [Space(5)] [KeywordEnum(UV, Triplanar)] _SurfaceTextureMode ("Surface Texture Mode", Float) = 0
		[Toggle] _UseVertexColor ("Use Vertex Color", Float) = 0
		_BaseColor ("Base color", Color) = (1,1,1,1)
		_BaseMap ("Texture", 2D) = "white" {}
		[HideInInspector] _Cutoff ("Alpha Clipping", Range(0, 1)) = 0.5
		[Header(Emission)] [Space(5)] [HDR] _EmissionColor ("Emission Color", Color) = (0,0,0,1)
		_EmissionMap ("Emission Map", 2D) = "white" {}
		[Toggle] _InvertEmissionFresnel ("Invert Fresnel Emission", Range(0, 1)) = 0
		_UseEmissionFresnel ("Use Fresnel Emission", Range(0, 1)) = 0
		_EmissionFresnelPower ("Emission Fresnel Power", Float) = 1
		[Header(Normal)] [Space(5)] [Normal] _BumpMap ("Normal Map", 2D) = "bump" {}
		_BumpScale ("Scale", Float) = 2
		[Normal] _DetailNormalMap ("Normal Map (Detail)", 2D) = "bump" {}
		_DetailNormalMapScale ("Scale (Detail)", Float) = 3
		[Header(Outline)] [Space(5)] [Toggle(USE_OUTLINE_FLAT_SURFACE_REMOVAL)] _UseOutlineFlatSurfaceRemoval ("Use Outline Flat Surface Removal", Float) = 0
		_OutlineColor ("Outline Color", Color) = (0,0,0,1)
		_OutlineWidth ("Outline Width", Float) = 1
		_OutlineWidthMax ("Outline Width Max", Float) = 2
		_OutlineThreshold ("Outline Threshold", Float) = 0.0035
		[Header(CinematicLighting)] [Space(5)] _FrontSpotIntensity ("Front Spot Intensity", Range(0, 1)) = 0.35
		_DistanceToDecrease ("Distance To Decrease", Float) = 5
		[Header(Highlight)] [Space(5)] _HighlightIntensity ("Highlight Intensity", Range(0, 1)) = 1
		_HighlightRange ("Highlight Range", Range(0, 1)) = 0.5
		_HighlightDir ("Highlight Direction", Vector) = (-7,3,-5,1)
		[Header(Hatching)] [Space(5)] [KeywordEnum(Triplanar_OS, Triplanar_WS, ScreenSpace)] _TextureMode ("Texture Mode", Float) = 1
		_HatchingTex2 ("Hatching Texture (Outdoors)", 2D) = "white" {}
		_HatchingTex ("Hatching Texture (Caves)", 2D) = "white" {}
		_HatchingTexTile ("Hatching Texture Tile", Float) = 1
		[Header(Rendering)] [Space(5)] [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull Mode", Float) = 2
		[Enum(Off, 0, On, 1)] _ZWrite ("ZWrite", Float) = 1
		[Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 4
		[Header(Blending)] [Space(5)] [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Blend mode Source", Float) = 1
		[Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Blend mode Destination", Float) = 0
	}
	SubShader {
		Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

		Pass
		{
			Name "Universal Forward"
			Tags { "LightMode" = "UniversalForward" "ShadowSupport" = "true" }
			Blend [_SrcBlend] [_DstBlend]
			ZTest [_ZTest]
			ZWrite [_ZWrite]
			Cull [_Cull]

			HLSLPROGRAM
			#pragma target 3.5
			#pragma multi_compile_fog
			#pragma multi_compile_instancing
			#pragma shader_feature_local_fragment _TEXTUREMODE_TRIPLANAR_OS _TEXTUREMODE_TRIPLANAR_WS
			#pragma vertex Vert
			#pragma fragment Frag

			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#define _REFLECTION_PROBE_BLENDING
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

			float _SpookinessGlobal;

			// the original keeps the tangent fixed to world x instead of using the mesh tangent
			float3 BumpToWorld(float3 normalTS, float3 normalWS, float tangentSign)
			{
				float3 tangentWS = float3(1.0, 0.0, 0.0);
				float3 bitangentWS = cross(normalWS, tangentWS) * tangentSign;
				return normalTS.x * tangentWS + normalTS.y * bitangentWS + normalTS.z * normalWS;
			}

			// turns a direction given relative to the camera into a world direction
			float3 CameraRelativeDirection(float3 direction, float3 viewDirWS)
			{
				float3 right = float3(-viewDirWS.z, 0.0, viewDirWS.x);
				float3 up = float3(-viewDirWS.x * viewDirWS.y, viewDirWS.z * viewDirWS.z + viewDirWS.x * viewDirWS.x, -viewDirWS.y * viewDirWS.z);
				direction = normalize(direction);
				return direction.x * right + direction.y * up - direction.z * viewDirWS;
			}

			float DistanceToObject()
			{
				return max(distance(_WorldSpaceCameraPos, GetObjectToWorldMatrix()._m03_m13_m23), 1.0);
			}

			float3 VertexColorToLinear(float3 color)
			{
				return color * (color * (color * 0.305306011 + 0.682171111) + 0.012522878);
			}

			float3 TriplanarWeights(float3 normal)
			{
				float3 weights = abs(normal);
				return weights / dot(weights, 1.0);
			}

			#define SAMPLE_TRIPLANAR(tex, smp, position, weights) \
				(SAMPLE_TEXTURE2D(tex, smp, (position).zy) * (weights).x + \
				 SAMPLE_TEXTURE2D(tex, smp, (position).xz) * (weights).y + \
				 SAMPLE_TEXTURE2D(tex, smp, (position).xy) * (weights).z)

			// customFalloff: lights fade evenly to the end of their range instead of by the inverse square
			float3 AdditionalLights(float3 positionWS, float3 normalWS, bool customFalloff)
			{
				float3 sum = 0.0;
				uint count = GetAdditionalLightsCount();
				for (uint i = 0u; i < count; i++)
				{
					int index = GetPerObjectLightIndex(i);
					float4 position = _AdditionalLightsPosition[index];
					float4 attenuation = _AdditionalLightsAttenuation[index];
					float3 toLight = position.xyz - positionWS * position.w;
					float distanceSqr = max(dot(toLight, toLight), HALF_MIN);
					float3 direction = toLight * rsqrt(distanceSqr);
					float falloff;
					if (customFalloff)
					{
						falloff = saturate(1.0 - distanceSqr * attenuation.x);
						falloff *= falloff;
					}
					else
					{
						float factor = distanceSqr * attenuation.x;
						float fade = max(1.0 - factor * factor, 0.0);
						falloff = fade * fade / distanceSqr;
					}
					float spot = saturate(dot(_AdditionalLightsSpotDir[index].xyz, direction) * attenuation.z + attenuation.w);
					sum += _AdditionalLightsColor[index].rgb * (falloff * spot * spot * saturate(dot(normalWS, direction)));
				}
				return sum;
			}

			// picks the hatching channel for a brightness: r = brightest, a = darkest
			float Hatching(float4 hatch, float3 light, float scale)
			{
				float3 dark = 1.0 - light;
				float brightness = dot(1.0 - dark * dark * dark * 0.9, float3(0.2126, 0.7152, 0.0722));
				float4 weights = saturate(brightness * scale + float4(0.0, -1.0, -2.0, -3.0));
				weights.xyz -= weights.yzw;
				return dot(hatch, weights);
			}

			// differences between the depth of this pixel and its four neighbours
			float DepthEdge(float2 uv, float radius)
			{
				float2 size = radius * (_ScreenParams.zw - 1.0);
				float center = SampleSceneDepth(uv);
				return abs(center - SampleSceneDepth(uv + float2(size.x, 0.0)))
					+ abs(center - SampleSceneDepth(uv + float2(0.0, size.y)))
					+ abs(center - SampleSceneDepth(uv - float2(size.x, 0.0)))
					+ abs(center - SampleSceneDepth(uv - float2(0.0, size.y)));
			}

			CBUFFER_START(UnityPerMaterial)
			float4 _BaseMap_ST;
			float4 _BumpMap_ST;
			float4 _DetailNormalMap_ST;
			float4 _EmissionMap_ST;
			float4 _BaseColor;
			float _BumpScale;
			float _DetailNormalMapScale;
			float3 _EmissionColor;
			float _UseEmissionFresnel;
			float _InvertEmissionFresnel;
			float _EmissionFresnelPower;
			float _HatchingTexTile;
			float _UseCinematicLighting;
			float _DistanceToDecrease;
			float _HighlightIntensity;
			float3 _HighlightDir;
			float _HighlightRange;
			float _TestSlider;
			float _TestValue;
			float _SurfaceTextureMode;
			float _UseVertexColor;
			float _Cutoff;
			float _UseOutlineFlatSurfaceRemoval;
			float4 _OutlineColor;
			float _OutlineWidth;
			float _OutlineWidthMax;
			float _OutlineThreshold;
			float _FrontSpotIntensity;
			float _TextureMode;
		CBUFFER_END

			// set per lamp from RedGreenView, with a MaterialPropertyBlock
			UNITY_INSTANCING_BUFFER_START(PerLamp)
				UNITY_DEFINE_INSTANCED_PROP(float, _IsGreen)
				UNITY_DEFINE_INSTANCED_PROP(float, _IsEvil)
			UNITY_INSTANCING_BUFFER_END(PerLamp)

			TEXTURE2D(_BumpMap);
			SAMPLER(sampler_BumpMap);
			TEXTURE2D(_EmissionMap);
			SAMPLER(sampler_EmissionMap);
			TEXTURE2D(_DetailNormalMap);
			SAMPLER(sampler_DetailNormalMap);
			TEXTURE2D(_HatchingTex);
			SAMPLER(sampler_HatchingTex);

			struct Attributes
			{
				float4 positionOS : POSITION;
				float3 normalOS : NORMAL;
				float4 tangentOS : TANGENT;
				float2 uv0 : TEXCOORD0;
				UNITY_VERTEX_INPUT_INSTANCE_ID
			};

			struct Varyings
			{
				float4 positionCS : SV_POSITION;
				float2 uvEmission : TEXCOORD0;
				float4 uvBumpDetail : TEXCOORD1;
				float3 positionWS : TEXCOORD2;
				float3 positionOS : TEXCOORD3;
				float3 normalWS : TEXCOORD4;
				float3 normalOS : TEXCOORD5;
				float3 highlightDirWS : TEXCOORD6;
				float3 misc : TEXCOORD7;             // x = distance to the object, y = fog, z = tangent sign
				float3 viewDirTS : TEXCOORD8;
				float4 lampColor : TEXCOORD9;        // a = evil
				UNITY_VERTEX_OUTPUT_STEREO
			};

			Varyings Vert(Attributes input)
			{
				Varyings output = (Varyings)0;
				UNITY_SETUP_INSTANCE_ID(input);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
				output.positionOS = input.positionOS.xyz;
				output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
				output.positionCS = TransformWorldToHClip(output.positionWS);
				output.normalWS = TransformObjectToWorldNormal(input.normalOS);
				output.normalOS = input.normalOS;
				output.uvEmission = TRANSFORM_TEX(input.uv0, _EmissionMap);
				output.uvBumpDetail = float4(TRANSFORM_TEX(input.uv0, _BumpMap), TRANSFORM_TEX(input.uv0, _DetailNormalMap));

				float3 viewDirWS = GetWorldSpaceNormalizeViewDir(output.positionWS);
				output.highlightDirWS = CameraRelativeDirection(_HighlightDir.xyz, viewDirWS);
				output.misc = float3(DistanceToObject(), ComputeFogFactor(output.positionCS.z), GetOddNegativeScale() * input.tangentOS.w);

				float3 viewDirOS = mul((float3x3)GetWorldToObjectMatrix(), viewDirWS);
				float3 bitangentOS = cross(input.normalOS, input.tangentOS.xyz) * input.tangentOS.w;
				output.viewDirTS = float3(dot(input.tangentOS.xyz, viewDirOS), dot(bitangentOS, viewDirOS), dot(input.normalOS, viewDirOS));

				// two lamps on one mesh: z above 0.018 is the red one, below is the green one
				float3 red = float3(1.5, 0.05, 0.0);
				float3 green = float3(0.1, 1.3, 0.0);
				float isGreen = UNITY_ACCESS_INSTANCED_PROP(PerLamp, _IsGreen);
				float isEvil = UNITY_ACCESS_INSTANCED_PROP(PerLamp, _IsEvil);
				float3 lamp = input.positionOS.z <= 0.018 ? green * isGreen : red * (1.0 - isGreen);
				output.lampColor = float4(lerp(lamp, red, isEvil), isEvil);
				return output;
			}

			float4 Frag(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
			{
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
				float3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
				float3 meshNormalWS = input.normalWS * IS_FRONT_VFACE(face, 1.0, -1.0);
				float3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uvBumpDetail.xy), _BumpScale);
				normalTS += UnpackNormalScale(SAMPLE_TEXTURE2D(_DetailNormalMap, sampler_DetailNormalMap, input.uvBumpDetail.zw), _DetailNormalMapScale);
				float3 normalWS = BumpToWorld(normalTS * 0.5, meshNormalWS, input.misc.z);
				float ndv = saturate(dot(viewDirWS, normalWS));

				// the light sits behind the glass, so it moves against the view
				float2 lampMap = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, input.uvEmission + input.viewDirTS.xy * -5.0).rb * _EmissionColor.rb;
				float lamp = lerp(lampMap.x, lampMap.y * 5.0, input.lampColor.a);
				float fresnel = pow(ndv, _EmissionFresnelPower) * _UseEmissionFresnel;
				fresnel = lerp(fresnel, 1.0 - fresnel, _InvertEmissionFresnel);
				lamp *= 1.0 - fresnel;

				float closeness = saturate(1.0 - input.misc.x / _DistanceToDecrease);
				float rim = saturate(dot(input.highlightDirWS, normalWS)) * (1.0 - ndv);
				float highlight = step(1.0 - _HighlightRange * 1.5 * closeness, rim) * _UseCinematicLighting * _HighlightIntensity;

				#ifdef _TEXTUREMODE_TRIPLANAR_OS
				float4 hatch = SAMPLE_TRIPLANAR(_HatchingTex, sampler_HatchingTex, input.positionOS * _HatchingTexTile, TriplanarWeights(input.normalOS));
				#else
				float4 hatch = SAMPLE_TRIPLANAR(_HatchingTex, sampler_HatchingTex, input.positionWS * _HatchingTexTile, TriplanarWeights(normalWS));
				#endif

				float3 light = saturate(dot(normalWS, _MainLightPosition.xyz)) * unity_LightData.z * _MainLightColor.rgb;
				light += AdditionalLights(input.positionWS, normalWS, true);
				float3 color = light * _BaseColor.rgb * Hatching(hatch, light, 2.8) + highlight;
				color += lamp * input.lampColor.rgb;
				return float4(MixFog(color, input.misc.y), _BaseColor.a);
			}
			ENDHLSL
		}

		Pass
		{
			Name "DepthOnly"
			Tags { "LightMode" = "DepthOnly" }
			Blend [_SrcBlend] [_DstBlend]
			ZTest [_ZTest]
			ZWrite On
			ColorMask R
			Cull [_Cull]

			HLSLPROGRAM
			#pragma target 3.5
			#pragma multi_compile_instancing
			#pragma vertex DepthVert
			#pragma fragment DepthFrag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

			CBUFFER_START(UnityPerMaterial)
			float4 _BaseMap_ST;
			float4 _BumpMap_ST;
			float4 _DetailNormalMap_ST;
			float4 _EmissionMap_ST;
			float4 _BaseColor;
			float _BumpScale;
			float _DetailNormalMapScale;
			float3 _EmissionColor;
			float _UseEmissionFresnel;
			float _InvertEmissionFresnel;
			float _EmissionFresnelPower;
			float _HatchingTexTile;
			float _UseCinematicLighting;
			float _DistanceToDecrease;
			float _HighlightIntensity;
			float3 _HighlightDir;
			float _HighlightRange;
			float _TestSlider;
			float _TestValue;
			float _SurfaceTextureMode;
			float _UseVertexColor;
			float _Cutoff;
			float _UseOutlineFlatSurfaceRemoval;
			float4 _OutlineColor;
			float _OutlineWidth;
			float _OutlineWidthMax;
			float _OutlineThreshold;
			float _FrontSpotIntensity;
			float _TextureMode;
		CBUFFER_END

			struct DepthAttributes
			{
				float4 positionOS : POSITION;
				UNITY_VERTEX_INPUT_INSTANCE_ID
			};

			struct DepthVaryings
			{
				float4 positionCS : SV_POSITION;
				UNITY_VERTEX_OUTPUT_STEREO
			};

			DepthVaryings DepthVert(DepthAttributes input)
			{
				DepthVaryings output = (DepthVaryings)0;
				UNITY_SETUP_INSTANCE_ID(input);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
				output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
				return output;
			}

			float DepthFrag(DepthVaryings input) : SV_Target
			{
				return input.positionCS.z;
			}
			ENDHLSL
		}

		Pass
		{
			Name "DepthNormals"
			Tags { "LightMode" = "DepthNormals" }
			Blend [_SrcBlend] [_DstBlend]
			ZTest [_ZTest]
			ZWrite On
			Cull [_Cull]

			HLSLPROGRAM
			#pragma target 3.5
			#pragma multi_compile_instancing
			#pragma shader_feature_local _NORMALMAP
			#pragma vertex NormalsVert
			#pragma fragment NormalsFrag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

			CBUFFER_START(UnityPerMaterial)
			float4 _BaseMap_ST;
			float4 _BumpMap_ST;
			float4 _DetailNormalMap_ST;
			float4 _EmissionMap_ST;
			float4 _BaseColor;
			float _BumpScale;
			float _DetailNormalMapScale;
			float3 _EmissionColor;
			float _UseEmissionFresnel;
			float _InvertEmissionFresnel;
			float _EmissionFresnelPower;
			float _HatchingTexTile;
			float _UseCinematicLighting;
			float _DistanceToDecrease;
			float _HighlightIntensity;
			float3 _HighlightDir;
			float _HighlightRange;
			float _TestSlider;
			float _TestValue;
			float _SurfaceTextureMode;
			float _UseVertexColor;
			float _Cutoff;
			float _UseOutlineFlatSurfaceRemoval;
			float4 _OutlineColor;
			float _OutlineWidth;
			float _OutlineWidthMax;
			float _OutlineThreshold;
			float _FrontSpotIntensity;
			float _TextureMode;
		CBUFFER_END

			TEXTURE2D(_BumpMap);
			SAMPLER(sampler_BumpMap);

			struct NormalsAttributes
			{
				float4 positionOS : POSITION;
				float3 normalOS : NORMAL;
				float4 tangentOS : TANGENT;
				float2 uv0 : TEXCOORD0;
				UNITY_VERTEX_INPUT_INSTANCE_ID
			};

			struct NormalsVaryings
			{
				float4 positionCS : SV_POSITION;
				float2 uv : TEXCOORD0;
				float3 normalWS : TEXCOORD1;
				float3 tangentWS : TEXCOORD2;
				float3 bitangentWS : TEXCOORD3;
				UNITY_VERTEX_OUTPUT_STEREO
			};

			NormalsVaryings NormalsVert(NormalsAttributes input)
			{
				NormalsVaryings output = (NormalsVaryings)0;
				UNITY_SETUP_INSTANCE_ID(input);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
				output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
				output.uv = TRANSFORM_TEX(input.uv0, _BaseMap);
				VertexNormalInputs normals = GetVertexNormalInputs(input.normalOS, input.tangentOS);
				output.normalWS = normals.normalWS;
				output.tangentWS = normals.tangentWS;
				output.bitangentWS = normals.bitangentWS;
				return output;
			}

			float4 NormalsFrag(NormalsVaryings input) : SV_Target
			{
				float3 normalWS = input.normalWS;
				#ifdef _NORMALMAP
				float3 normalTS = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv));
				normalWS = normalTS.x * input.tangentWS + normalTS.y * input.bitangentWS + normalTS.z * input.normalWS;
				#endif
				return float4(normalize(normalWS), 0.0);
			}
			ENDHLSL
		}
	}
}
