Shader "AnimalCompany/UberShader" {
	Properties {
		[Header(Test)] [Space(5)] _TestSlider ("Test Slider", Range(0, 1)) = 0.5
		_TestValue ("Test Value", Float) = 1
		_SpookinessLocal ("Spookiness Local (Additional)", Range(-1, 1)) = 0
		[Header(Surface)] [Space(5)] [KeywordEnum(UV, Triplanar)] _SurfaceTextureMode ("Surface Texture Mode", Float) = 0
		[Toggle] _UseVertexColor ("Use Vertex Color", Float) = 0
		_BaseColor ("Base color", Color) = (1,1,1,1)
		_BaseMap ("Texture", 2D) = "white" {}
		[HideInInspector] _Cutoff ("Alpha Clipping", Range(0, 1)) = 0.5
		[Header(UVScroll)] [Space(5)] [Toggle(USE_UVSCROLL)] _UseUVScroll ("Use UV Scroll", Float) = 0
		_UVScrollSpeed ("UV Scroll Speed", Vector) = (1,0,0,0)
		[Header(Emission)] [Space(5)] [HDR] _EmissionColor ("Emission Color", Color) = (0,0,0,1)
		_EmissionMap ("Emission Map", 2D) = "white" {}
		[Toggle] _InvertEmissionFresnel ("Invert Fresnel Emission", Range(0, 1)) = 0
		_UseEmissionFresnel ("Use Fresnel Emission", Range(0, 1)) = 0
		_EmissionFresnelPower ("Emission Fresnel Power", Float) = 1
		[Header(ColorAdditive)] [Space(5)] [HDR] _ColorAdditive ("Color Additive", Color) = (0,0,0,1)
		[Header(Normal)] [Space(5)] [Normal] _BumpMap ("Normal Map", 2D) = "bump" {}
		_BumpScale ("Scale", Float) = 2
		[Normal] _DetailNormalMap ("Normal Map (Detail)", 2D) = "bump" {}
		_DetailNormalMapScale ("Scale (Detail)", Float) = 3
		[Header(AO)] [Space(5)] _OcclusionMap ("AO(r), Mask(g)", 2D) = "white" {}
		_OcclusionStrength ("Ambient Occlusion Intensity", Range(0, 5)) = 1
		_MaskStrength ("Mask Strength", Range(0, 1)) = 0
		[Header(Posterize)] [Space(5)] _PosterizeEdgeBright ("Posterize Edge Bright", Range(0, 1)) = 0.3
		_PosterizeEdgeDark ("Posterize Edge Dark", Range(0, 1)) = 0.05
		_PosterizeBrightness ("Posterize Brightness", Range(0, 1)) = 0.7
		[Header(Outline)] [Space(5)] [Toggle(USE_OUTLINE_FLAT_SURFACE_REMOVAL)] _UseOutlineFlatSurfaceRemoval ("Use Outline Flat Surface Removal", Float) = 0
		_OutlineColor ("Outline Color", Color) = (0,0,0,1)
		_OutlineWidth ("Outline Width", Float) = 1
		_OutlineWidthMax ("Outline Width Max", Float) = 2
		_OutlineThreshold ("Outline Threshold", Float) = 0.0035
		[Header(CinematicLighting)] [Space(5)] [Toggle] _UseCinematicLighting ("Use Cinematic Lighting", Range(0, 1)) = 1
		_FrontSpotIntensity ("Front Spot Intensity", Range(0, 1)) = 0.35
		_DistanceToDecrease ("Distance To Decrease", Float) = 5
		[Header(Highlight)] [Space(5)] _HighlightIntensity ("Highlight Intensity", Range(0, 1)) = 1
		_HighlightRange ("Highlight Range", Range(0, 1)) = 0.5
		_HighlightDir ("Highlight Direction", Vector) = (-7,3,-5,1)
		[Header(Reflection)] [Space(5)] [Toggle(USE_REFLECTION)] _UseReflection ("Use Reflection", Range(0, 1)) = 0
		_ReflectionFresnelPower ("Reflection Fresnel Power", Float) = 1.5
		_ReflectionIntensity ("Reflection Intensity", Range(0, 1)) = 0
		_Roughness ("Roughness", Float) = 0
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
			#pragma multi_compile _ LIGHTMAP_ON
			#pragma shader_feature_local_fragment _TEXTUREMODE_TRIPLANAR_OS _TEXTUREMODE_TRIPLANAR_WS
			#pragma multi_compile_fragment _ _DISABLE_CUSTOM_ATTEN
			#pragma shader_feature_local_fragment _SURFACETEXTUREMODE_UV _SURFACETEXTUREMODE_TRIPLANAR
			#pragma shader_feature_local USE_UVSCROLL
			#pragma shader_feature_local_fragment USE_REFLECTION
			#define UBER_FULL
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
			float _SpookinessLocal;
			float2 _UVScrollSpeed;
			float4 _BaseMap_ST;
			float4 _BumpMap_ST;
			float4 _DetailNormalMap_ST;
			float4 _EmissionMap_ST;
			float4 _OcclusionMap_ST;
			float _UseVertexColor;
			float4 _BaseColor;
			float _BumpScale;
			float _DetailNormalMapScale;
			float _OcclusionStrength;
			float _MaskStrength;
			float3 _EmissionColor;
			float _UseEmissionFresnel;
			float _InvertEmissionFresnel;
			float _EmissionFresnelPower;
			float3 _ColorAdditive;
			float _PosterizeEdgeBright;
			float _PosterizeEdgeDark;
			float _PosterizeBrightness;
			float _HatchingTexTile;
			float _UseCinematicLighting;
			float _FrontSpotIntensity;
			float _DistanceToDecrease;
			float _HighlightIntensity;
			float3 _HighlightDir;
			float _HighlightRange;
			float _ReflectionFresnelPower;
			float _ReflectionIntensity;
			float _Roughness;
			float _TestSlider;
			float _TestValue;
			float _SurfaceTextureMode;
			float _Cutoff;
			float _UseUVScroll;
			float _UseOutlineFlatSurfaceRemoval;
			float4 _OutlineColor;
			float _OutlineWidth;
			float _OutlineWidthMax;
			float _OutlineThreshold;
			float _UseReflection;
			float _TextureMode;
		CBUFFER_END

			TEXTURE2D(_BaseMap);
			SAMPLER(sampler_BaseMap);
			TEXTURE2D(_BumpMap);
			SAMPLER(sampler_BumpMap);
			TEXTURE2D(_EmissionMap);
			SAMPLER(sampler_EmissionMap);
			TEXTURE2D(_DetailNormalMap);
			SAMPLER(sampler_DetailNormalMap);
			TEXTURE2D(_OcclusionMap);
			SAMPLER(sampler_OcclusionMap);
			TEXTURE2D(_HatchingTex);
			SAMPLER(sampler_HatchingTex);
			TEXTURE2D(_HatchingTex2);
			SAMPLER(sampler_HatchingTex2);

			struct Attributes
			{
				float4 positionOS : POSITION;
				float3 normalOS : NORMAL;
				float4 tangentOS : TANGENT;
				float4 color : COLOR;
				float2 uv0 : TEXCOORD0;
				float2 uv1 : TEXCOORD1;
				UNITY_VERTEX_INPUT_INSTANCE_ID
			};

			struct Varyings
			{
				float4 positionCS : SV_POSITION;
				float4 uv : TEXCOORD0;               // xy = uv0, zw = uv1
				float4 uvBaseEmission : TEXCOORD1;
				float4 uvBumpDetail : TEXCOORD2;
				float4 uvLightmapOcclusion : TEXCOORD3;
				float3 positionWS : TEXCOORD4;
				float3 positionOS : TEXCOORD5;
				float3 normalWS : TEXCOORD6;
				float3 normalOS : TEXCOORD7;
				float3 highlightDirWS : TEXCOORD8;
				float4 misc : TEXCOORD9;             // x = distance to the object, y = fog, z = tangent sign
				float4 color : COLOR;
				UNITY_VERTEX_OUTPUT_STEREO
			};

			// main light: posterized in normal places, smooth where it is spooky
			float3 PosterizedMainLight(float3 normalWS, float spookiness)
			{
				float ndl = dot(normalWS, _MainLightPosition.xyz);
				float lit = saturate(ndl) * unity_LightData.z;
				float level = lerp(_PosterizeBrightness, 1.0, step(1.0 - _PosterizeEdgeBright, lit));
				level *= 1.0 - step(lit, _PosterizeEdgeDark);
				float posterized = (ndl * 0.5 + 0.5) * level;
				return lerp(posterized, lit, spookiness) * _MainLightColor.rgb;
			}

			Varyings Vert(Attributes input)
			{
				Varyings output = (Varyings)0;
				UNITY_SETUP_INSTANCE_ID(input);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

				float3 positionOS = input.positionOS.xyz;
				#ifdef UBER_STRETCHY
				// the far end (uv1.y = 1) follows the stretch matrix, the near end stays
				float3 stretched = mul(_StretchMtx, float4(positionOS, 1.0)).xyz;
				positionOS = lerp(positionOS, stretched, smoothstep(0.1, 0.9, input.uv1.y));
				#endif
				output.positionWS = TransformObjectToWorld(positionOS);
				output.positionCS = TransformWorldToHClip(output.positionWS);
				output.positionOS = input.positionOS.xyz;
				output.normalWS = TransformObjectToWorldNormal(input.normalOS);
				output.normalOS = input.normalOS;

				float2 uv = input.uv0;
				#ifdef USE_UVSCROLL
				uv += _UVScrollSpeed.xy * _Time.w;
				#endif
				output.uv = float4(input.uv0, input.uv1);
				output.uvBaseEmission = float4(TRANSFORM_TEX(uv, _BaseMap), TRANSFORM_TEX(uv, _EmissionMap));
				output.uvBumpDetail = float4(TRANSFORM_TEX(uv, _BumpMap), TRANSFORM_TEX(uv, _DetailNormalMap));
				#ifdef UBER_FULL
				output.uvLightmapOcclusion.zw = TRANSFORM_TEX(uv, _OcclusionMap);
				#else
				output.uvLightmapOcclusion.zw = input.uv0;
				#endif
				#ifdef LIGHTMAP_ON
				output.uvLightmapOcclusion.xy = input.uv1 * unity_LightmapST.xy + unity_LightmapST.zw;
				#endif

				output.highlightDirWS = CameraRelativeDirection(_HighlightDir.xyz, GetWorldSpaceNormalizeViewDir(output.positionWS));
				output.misc = float4(DistanceToObject(), ComputeFogFactor(output.positionCS.z), GetOddNegativeScale() * input.tangentOS.w, 0.0);
				#ifdef UBER_BACKPACK
				output.color = input.color;
				#else
				output.color = float4(VertexColorToLinear(input.color.rgb), input.color.a);
				#endif
				return output;
			}

			float4 Frag(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
			{
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
				float spookiness = saturate(_SpookinessGlobal + _SpookinessLocal);
				float3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
				float3 meshNormalWS = input.normalWS * IS_FRONT_VFACE(face, 1.0, -1.0);

				// textures
				#ifdef _SURFACETEXTUREMODE_TRIPLANAR
				float3 meshWeights = TriplanarWeights(meshNormalWS);
				float3 bumpPosition = (input.positionWS + input.uvBumpDetail.xyy) * _BumpMap_ST.x;
				float3 detailPosition = (input.positionWS + _DetailNormalMap_ST.zww) * _DetailNormalMap_ST.x;
				float4 packedBump = SAMPLE_TRIPLANAR(_BumpMap, sampler_BumpMap, bumpPosition, meshWeights);
				float4 packedDetail = SAMPLE_TRIPLANAR(_DetailNormalMap, sampler_DetailNormalMap, detailPosition, meshWeights);
				#else
				float4 packedBump = SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uvBumpDetail.xy);
				float4 packedDetail = SAMPLE_TEXTURE2D(_DetailNormalMap, sampler_DetailNormalMap, input.uvBumpDetail.zw);
				#endif
				float3 normalTS = (UnpackNormalScale(packedBump, _BumpScale) + UnpackNormalScale(packedDetail, _DetailNormalMapScale)) * 0.5;
				float3 normalWS = BumpToWorld(normalTS, meshNormalWS, input.misc.z);

				#ifdef _SURFACETEXTUREMODE_TRIPLANAR
				float3 basePosition = (input.positionWS + input.uvBaseEmission.xyy) * _BaseMap_ST.x;
				float4 baseMap = SAMPLE_TRIPLANAR(_BaseMap, sampler_BaseMap, basePosition, TriplanarWeights(normalWS));
				float3 emissionPosition = (input.positionWS + input.uvBaseEmission.zww) * _EmissionMap_ST.x;
				float3 emission = SAMPLE_TRIPLANAR(_EmissionMap, sampler_EmissionMap, emissionPosition, meshWeights).rgb;
				#else
				float4 baseMap = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uvBaseEmission.xy);
				float3 emission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, input.uvBaseEmission.zw).rgb;
				#endif

				float2 occlusionMask = SAMPLE_TEXTURE2D(_OcclusionMap, sampler_OcclusionMap, input.uvLightmapOcclusion.zw).rg;
				float occlusion = pow(saturate(occlusionMask.r), _OcclusionStrength);
				float4 albedo = baseMap * _BaseColor;
				#ifdef UBER_FULL
				albedo.rgb = lerp(baseMap.rgb, albedo.rgb, saturate(occlusionMask.g + 1.0 - _MaskStrength));
				#endif
				albedo *= saturate(input.color + 1.0 - _UseVertexColor);

				// light
				float ndv = saturate(dot(viewDirWS, normalWS));
				float3 light = PosterizedMainLight(normalWS, spookiness) * occlusion;
				#ifdef _DISABLE_CUSTOM_ATTEN
				light += AdditionalLights(input.positionWS, normalWS, false);
				#else
				light += AdditionalLights(input.positionWS, normalWS, true);
				#endif

				// a soft light from the camera, and a hard highlight on the edge, both only close by
				float closeness = saturate(1.0 - input.misc.x / _DistanceToDecrease);
				light += ndv * ndv * ndv * _FrontSpotIntensity * closeness * _UseCinematicLighting;
				float rim = saturate(dot(input.highlightDirWS, normalWS)) * (1.0 - ndv);
				float highlight = step(1.0 - _HighlightRange * 1.5 * closeness, rim) * _UseCinematicLighting * _HighlightIntensity;

				#ifdef LIGHTMAP_ON
				light += SampleLightmap(input.uvLightmapOcclusion.xy, normalWS);
				#endif
				light += max(SampleSH(normalWS), 0.0) * occlusion;

				// hatching
				#ifdef _TEXTUREMODE_TRIPLANAR_OS
				float3 hatchPosition = input.positionOS * _HatchingTexTile;
				float3 hatchWeights = TriplanarWeights(input.normalOS);
				#else
				float3 hatchPosition = input.positionWS * _HatchingTexTile;
				float3 hatchWeights = TriplanarWeights(normalWS);
				#endif
				float4 hatchCaves = SAMPLE_TRIPLANAR(_HatchingTex, sampler_HatchingTex, hatchPosition, hatchWeights);
				float4 hatchOutdoors = SAMPLE_TRIPLANAR(_HatchingTex2, sampler_HatchingTex2, hatchPosition, hatchWeights);
				float hatching = Hatching(lerp(hatchOutdoors, hatchCaves, spookiness), light, min(1.7 - spookiness, 1.0) * 4.0);

				float3 color = albedo.rgb * light * hatching + highlight;

				#ifdef USE_REFLECTION
				float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
				float3 reflection = GlossyEnvironmentReflection(reflect(-viewDirWS, normalWS), input.positionWS, _Roughness, 1.0, screenUV);
				reflection *= pow(saturate(1.0 - ndv + _ReflectionIntensity), _ReflectionFresnelPower) * _ReflectionIntensity;
				color += reflection * occlusion;
				#endif

				float fresnel = pow(ndv, _EmissionFresnelPower) * _UseEmissionFresnel;
				fresnel = lerp(fresnel, 1.0 - fresnel, _InvertEmissionFresnel);
				color += emission * _EmissionColor.rgb * (1.0 - fresnel);

				#ifdef UBER_FULL
				color += _ColorAdditive.rgb;
				#endif
				#ifdef UBER_BACKPACK
				// dark towards the bottom of the bag
				float depth = smoothstep(0.2, 0.9, input.uv.w);
				color *= depth * depth * depth;
				#endif
				return float4(MixFog(color, input.misc.y), albedo.a);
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
			float _SpookinessLocal;
			float2 _UVScrollSpeed;
			float4 _BaseMap_ST;
			float4 _BumpMap_ST;
			float4 _DetailNormalMap_ST;
			float4 _EmissionMap_ST;
			float4 _OcclusionMap_ST;
			float _UseVertexColor;
			float4 _BaseColor;
			float _BumpScale;
			float _DetailNormalMapScale;
			float _OcclusionStrength;
			float _MaskStrength;
			float3 _EmissionColor;
			float _UseEmissionFresnel;
			float _InvertEmissionFresnel;
			float _EmissionFresnelPower;
			float3 _ColorAdditive;
			float _PosterizeEdgeBright;
			float _PosterizeEdgeDark;
			float _PosterizeBrightness;
			float _HatchingTexTile;
			float _UseCinematicLighting;
			float _FrontSpotIntensity;
			float _DistanceToDecrease;
			float _HighlightIntensity;
			float3 _HighlightDir;
			float _HighlightRange;
			float _ReflectionFresnelPower;
			float _ReflectionIntensity;
			float _Roughness;
			float _TestSlider;
			float _TestValue;
			float _SurfaceTextureMode;
			float _Cutoff;
			float _UseUVScroll;
			float _UseOutlineFlatSurfaceRemoval;
			float4 _OutlineColor;
			float _OutlineWidth;
			float _OutlineWidthMax;
			float _OutlineThreshold;
			float _UseReflection;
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
			float _SpookinessLocal;
			float2 _UVScrollSpeed;
			float4 _BaseMap_ST;
			float4 _BumpMap_ST;
			float4 _DetailNormalMap_ST;
			float4 _EmissionMap_ST;
			float4 _OcclusionMap_ST;
			float _UseVertexColor;
			float4 _BaseColor;
			float _BumpScale;
			float _DetailNormalMapScale;
			float _OcclusionStrength;
			float _MaskStrength;
			float3 _EmissionColor;
			float _UseEmissionFresnel;
			float _InvertEmissionFresnel;
			float _EmissionFresnelPower;
			float3 _ColorAdditive;
			float _PosterizeEdgeBright;
			float _PosterizeEdgeDark;
			float _PosterizeBrightness;
			float _HatchingTexTile;
			float _UseCinematicLighting;
			float _FrontSpotIntensity;
			float _DistanceToDecrease;
			float _HighlightIntensity;
			float3 _HighlightDir;
			float _HighlightRange;
			float _ReflectionFresnelPower;
			float _ReflectionIntensity;
			float _Roughness;
			float _TestSlider;
			float _TestValue;
			float _SurfaceTextureMode;
			float _Cutoff;
			float _UseUVScroll;
			float _UseOutlineFlatSurfaceRemoval;
			float4 _OutlineColor;
			float _OutlineWidth;
			float _OutlineWidthMax;
			float _OutlineThreshold;
			float _UseReflection;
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
