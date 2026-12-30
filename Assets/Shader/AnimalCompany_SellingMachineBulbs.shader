Shader "AnimalCompany/SellingMachineBulbs" {
	Properties {
		[Header(Test)] [Space(5)] _TestSlider ("Test Slider", Range(0, 1)) = 0.5
		_TestValue ("Test Value", Float) = 1
		_SpookinessLocal ("Spookiness Local (Additional)", Range(-1, 1)) = 0
		[Header(Surface)] [Space(5)] _BaseColor ("Base color", Color) = (1,1,1,1)
		_BaseMap ("Texture", 2D) = "white" {}
		[Header(Emission)] [Space(5)] [HDR] _EmissionColor ("Emission Color", Color) = (0,0,0,1)
		_EmissionMap ("Emission Map", 2D) = "white" {}
		_UseEmissionFresnel ("Use Fresnel Emission", Range(0, 1)) = 0
		_InvertEmissionFresnel ("Invert Fresnel Emission", Range(0, 1)) = 0
		[Header(BulbEffect)] [Space(5)] _UseBulbEffect ("Use Bulb Effect", Range(0, 1)) = 0
		_EmissionFresnelPower ("Emission Fresnel Power", Float) = 5
		_EmissionIntensity ("Emission Intensity", Float) = 1
		[Header(Posterize)] [Space(5)] _PosterizeEdgeBright ("Posterize Edge Bright", Range(0, 1)) = 0.3
		_PosterizeEdgeDark ("Posterize Edge Dark", Range(0, 1)) = 0.05
		_PosterizeBrightness ("Posterize Brightness", Range(0, 1)) = 0.7
		[Header(Outline)] [Space(5)] [Toggle(USE_OUTLINE_FLAT_SURFACE_REMOVAL)] _UseOutlineFlatSurfaceRemoval ("Use Outline Flat Surface Removal", Float) = 1
		_OutlineColor ("Outline Color", Color) = (0,0,0,1)
		_OutlineWidth ("Outline Width", Float) = 1
		_OutlineWidthMax ("Outline Width Max", Float) = 2
		_OutlineThreshold ("Outline Threshold", Float) = 0.0035
		[Header(Highlight)] [Space(5)] _HighlightIntensity ("Highlight Intensity", Range(0, 1)) = 1
		_HighlightRange ("Highlight Range", Range(0, 1)) = 0.5
		_HighlightDir ("Highlight Direction", Vector) = (-7,3,-5,1)
		_DistanceToDecrease ("Distance To Decrease", Float) = 5
		[Header(Hatching)] [Space(5)] [KeywordEnum(UV1, UV2, Triplanar, ScreenSpace)] _TextureMode ("Texture Mode", Float) = 2
		[KeywordEnum(OS, WS)] _TriplanarSpace ("Triplanar Space", Float) = 0
		_HatchingTex2 ("Hatching Texture (Outdoors)", 2D) = "white" {}
		_HatchingTex ("Hatching Texture (Caves)", 2D) = "white" {}
		_HatchingTexTile ("Hatching Texture Tile", Float) = 1
		[Header(Rendering)] [Space(5)] [Enum(UnityEngine.Rendering.CullMode)] _Culling ("Cull Mode", Float) = 2
		[Enum(Off, 0, On, 1)] _ZWrite ("ZWrite", Float) = 1
		[Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 4
		[Header(Blending)] [Space(5)] [Enum(UnityEngine.Rendering.BlendMode)] _BlendSrc ("Blend mode Source", Float) = 1
		[Enum(UnityEngine.Rendering.BlendMode)] _BlendDst ("Blend mode Destination", Float) = 0
	}
	SubShader {
		Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

		Pass
		{
			Name "Universal Forward"
			Tags { "LightMode" = "UniversalForward" "ShadowSupport" = "true" }
			Blend [_BlendSrc] [_BlendDst]
			ZTest [_ZTest]
			ZWrite [_ZWrite]
			Cull [_Culling]

			HLSLPROGRAM
			#pragma target 3.5
			#pragma multi_compile_fog
			#pragma multi_compile_instancing
			#pragma shader_feature_local_fragment _TEXTUREMODE_UV1 _TEXTUREMODE_TRIPLANAR
			#pragma vertex Vert
			#pragma fragment Frag
			#define _MAIN_LIGHT_SHADOWS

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
			float4 _BaseMap_ST;
			float4 _EmissionMap_ST;
			float4 _BaseColor;
			float _UseEmissionFresnel;
			float _InvertEmissionFresnel;
			float _UseBulbEffect;
			float _EmissionFresnelPower;
			float _EmissionIntensity;
			float _PosterizeEdgeBright;
			float _PosterizeEdgeDark;
			float _PosterizeBrightness;
			float _HatchingTexTile;
			float3 _HighlightDir;
			float _UseOutlineFlatSurfaceRemoval;
			float3 _OutlineColor;
			float _OutlineWidth;
			float _OutlineWidthMax;
			float _OutlineThreshold;
			float _TestSlider;
			float _TestValue;
			float4 _EmissionColor;
			float _HighlightIntensity;
			float _HighlightRange;
			float _DistanceToDecrease;
			float _TextureMode;
			float _TriplanarSpace;
			float _BlendSrc;
			float _BlendDst;
		CBUFFER_END

			TEXTURE2D(_BaseMap);
			SAMPLER(sampler_BaseMap);
			TEXTURE2D(_HatchingTex);
			SAMPLER(sampler_HatchingTex);
			TEXTURE2D(_HatchingTex2);
			SAMPLER(sampler_HatchingTex2);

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

			struct Attributes
			{
				float4 positionOS : POSITION;
				float3 normalOS : NORMAL;
				float4 color : COLOR;
				float2 uv0 : TEXCOORD0;
				UNITY_VERTEX_INPUT_INSTANCE_ID
			};

			struct Varyings
			{
				float4 positionCS : SV_POSITION;
				float2 uv0 : TEXCOORD0;
				float3 positionWS : TEXCOORD1;
				float3 positionOS : TEXCOORD2;
				float3 normalWS : TEXCOORD3;
				float4 screenPosition : TEXCOORD4;
				float4 shadowCoord : TEXCOORD5;
				float fog : TEXCOORD6;
				float4 color : COLOR;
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
				output.uv0 = input.uv0;
				output.color = input.color;
				output.screenPosition = ComputeScreenPos(output.positionCS);
				output.shadowCoord = TransformWorldToShadowCoord(output.positionWS);
				output.fog = ComputeFogFactor(output.positionCS.z);
				return output;
			}

			float3 RainbowColor(float3 color, float offset)
			{
				float4 P = lerp(float4(color.bg, -1.0, 2.0 / 3.0), float4(color.gb, 0.0, -1.0 / 3.0), step(color.b, color.g));
				float4 Q = lerp(float4(P.xyw, color.r), float4(color.r, P.yzx), step(P.x, color.r));
				float D = Q.x - min(Q.w, Q.y);
				float hue = abs(Q.z + (Q.w - Q.y) / (6.0 * D + 1e-10)) + offset;
				float3 rgb = saturate(abs(frac(hue + float3(1.0, 2.0 / 3.0, 1.0 / 3.0)) * 6.0 - 3.0) - 1.0);
				return Q.x * lerp(1.0, rgb, D / (Q.x + 1e-10));
			}

			float4 Frag(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
			{
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
				float spookiness = saturate(_SpookinessGlobal + _SpookinessLocal);
				float3 normalWS = input.normalWS * IS_FRONT_VFACE(face, 1.0, -1.0);
				float ndv = saturate(dot(GetWorldSpaceNormalizeViewDir(input.positionWS), normalWS));

				float radius = clamp(distance(_WorldSpaceCameraPos, input.positionWS) * _OutlineWidth, 1.0, _OutlineWidthMax);
				float edge = DepthEdge(input.screenPosition.xy / input.screenPosition.w, radius);
				edge *= saturate(ndv + 1.0 - _UseOutlineFlatSurfaceRemoval);
				float outline = step(_OutlineThreshold, edge);

				// every bulb has its own vertex color: it picks the hue and the moment it blinks
				bool useBulbs = _UseBulbEffect > 0.5;
				float seed = frac(sin(dot(input.color.xx, float2(12.9898, 78.233))) * 43758.55);
				float blink = step(0.2, frac(round(_Time.w * 40.0) * 0.03482 + seed)) * _EmissionIntensity;
				float glow = useBulbs ? blink : 0.0;
				float3 glowColor = useBulbs ? RainbowColor(input.color.rgb, _Time.z) : input.color.rgb;

				float fresnel = pow(ndv, _EmissionFresnelPower) * _UseEmissionFresnel;
				float3 emission = glow * glowColor * (_InvertEmissionFresnel > 0.5 ? fresnel : 1.0 - fresnel);

				float3 light = PosterizedMainLight(normalWS, spookiness);
				light += AdditionalLights(input.positionWS, normalWS, true);
				light += max(SampleSH(normalWS), 0.0);

				#ifdef _TEXTUREMODE_UV1
				float2 hatchUV = input.uv0 * _HatchingTexTile;
				float4 hatchCaves = SAMPLE_TEXTURE2D(_HatchingTex, sampler_HatchingTex, hatchUV);
				float4 hatchOutdoors = SAMPLE_TEXTURE2D(_HatchingTex2, sampler_HatchingTex2, hatchUV);
				#else
				float3 hatchPosition = input.positionOS * _HatchingTexTile;
				float3 hatchWeights = TriplanarWeights(normalWS);
				float4 hatchCaves = SAMPLE_TRIPLANAR(_HatchingTex, sampler_HatchingTex, hatchPosition, hatchWeights);
				float4 hatchOutdoors = SAMPLE_TRIPLANAR(_HatchingTex2, sampler_HatchingTex2, hatchPosition, hatchWeights);
				#endif
				float shadow = MainLightRealtimeShadow(input.shadowCoord);
				float hatching = Hatching(lerp(hatchOutdoors, hatchCaves, spookiness), light * shadow, min(1.7 - spookiness, 1.0) * 4.0);

				float4 baseMap = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv0);
				float3 albedo = lerp(_BaseColor.rgb, glowColor, saturate(glow)) * baseMap.rgb;
				float3 color = albedo * light * hatching + emission;
				color = lerp(color, _OutlineColor.rgb, outline);
				return float4(MixFog(color, input.fog), baseMap.a);
			}
			ENDHLSL
		}

		Pass
		{
			Name "DepthOnly"
			Tags { "LightMode" = "DepthOnly" }
			Blend [_BlendSrc] [_BlendDst]
			ZTest [_ZTest]
			ZWrite On
			ColorMask R
			Cull [_Culling]

			HLSLPROGRAM
			#pragma target 3.5
			#pragma multi_compile_instancing
			#pragma vertex DepthVert
			#pragma fragment DepthFrag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

			CBUFFER_START(UnityPerMaterial)
			float _SpookinessLocal;
			float4 _BaseMap_ST;
			float4 _EmissionMap_ST;
			float4 _BaseColor;
			float _UseEmissionFresnel;
			float _InvertEmissionFresnel;
			float _UseBulbEffect;
			float _EmissionFresnelPower;
			float _EmissionIntensity;
			float _PosterizeEdgeBright;
			float _PosterizeEdgeDark;
			float _PosterizeBrightness;
			float _HatchingTexTile;
			float3 _HighlightDir;
			float _UseOutlineFlatSurfaceRemoval;
			float3 _OutlineColor;
			float _OutlineWidth;
			float _OutlineWidthMax;
			float _OutlineThreshold;
			float _TestSlider;
			float _TestValue;
			float4 _EmissionColor;
			float _HighlightIntensity;
			float _HighlightRange;
			float _DistanceToDecrease;
			float _TextureMode;
			float _TriplanarSpace;
			float _BlendSrc;
			float _BlendDst;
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
			Blend [_BlendSrc] [_BlendDst]
			ZTest [_ZTest]
			ZWrite On
			Cull [_Culling]

			HLSLPROGRAM
			#pragma target 3.5
			#pragma multi_compile_instancing
			#pragma shader_feature_local _NORMALMAP
			#pragma vertex NormalsVert
			#pragma fragment NormalsFrag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

			CBUFFER_START(UnityPerMaterial)
			float _SpookinessLocal;
			float4 _BaseMap_ST;
			float4 _EmissionMap_ST;
			float4 _BaseColor;
			float _UseEmissionFresnel;
			float _InvertEmissionFresnel;
			float _UseBulbEffect;
			float _EmissionFresnelPower;
			float _EmissionIntensity;
			float _PosterizeEdgeBright;
			float _PosterizeEdgeDark;
			float _PosterizeBrightness;
			float _HatchingTexTile;
			float3 _HighlightDir;
			float _UseOutlineFlatSurfaceRemoval;
			float3 _OutlineColor;
			float _OutlineWidth;
			float _OutlineWidthMax;
			float _OutlineThreshold;
			float _TestSlider;
			float _TestValue;
			float4 _EmissionColor;
			float _HighlightIntensity;
			float _HighlightRange;
			float _DistanceToDecrease;
			float _TextureMode;
			float _TriplanarSpace;
			float _BlendSrc;
			float _BlendDst;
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
