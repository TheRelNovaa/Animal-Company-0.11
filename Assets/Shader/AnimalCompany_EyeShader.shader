Shader "AnimalCompany/EyeShader" {
	Properties {
		_PlayerVolume ("Player Volume", Range(0, 1)) = 0
		_EyeSizeSurprise ("Eye Size Surprise", Float) = 1.5
		[Header(Pupil Ratio)] _PupilRatio ("Pupil Ratio", Range(0, 2)) = 1
		_PupilRatioSurprise ("Pupil Ratio Surprise", Range(0, 2)) = 1
		[Header(Pupil)] _PupilColor ("Pupil Color", Color) = (0,0,0,1)
		_PupilSize ("Pupil Size", Float) = 0.45
		_PupilSizeSurprise ("Pupil Size Surprise", Float) = 0.1
		[Header(Pupil Ring)] _PupilRingColor ("Pupil Ring Color", Color) = (0.62,0.38,0.12,1)
		_PupilRingSize ("Pupil Ring Size", Float) = 0.55
		_PupilRingSizeSurprise ("Pupil Ring Size Surprise", Float) = 0.7
		[Header(Eye Corner)] _EyeCornerColor ("Eye Corner Color", Color) = (0.45,0.2,0.19,1)
		_EyeCornerPosition ("Eye Corner Position", Float) = 1.65
		_EyeCornerPositionSurprise ("Eye Corner Position Surprise", Float) = 1.8
		_EyeCornerRange ("Eye Corner Range", Float) = 1
		_EyeCornerPower ("Eye Corner Power", Float) = 0.8
		[Header(Specular)] _SpecularDir ("Specular Direction", Vector) = (-3,4,-5,1)
		_SpecularPower ("Specular Power", Float) = 128
		_SpecularIntensity ("Specular Intensity", Float) = 1
		_SpecularEnhance ("Specular Enhance", Float) = 0.005
		[Header(Reflection)] _ReflectionFresnelPower ("Reflection Fresnel Power", Float) = 1.5
		_ReflectionIntensity ("Reflection Intensity", Range(0, 1)) = 0
		_Roughness ("Roughness", Float) = 0
		[Header(Fresnel)] _FresnelHighlightPower ("Fresnel Highlight Power", Float) = 6
		[Header(Eye Shine)] _EyeShineSize ("Eye Shine Size", Float) = 0.4
		_EyeShineSizeSurprise ("Eye Shine Size Surprise", Float) = 0.4
		_EyeShineThreshold ("Eye Shine Threshold", Range(0, 1)) = 0.95
		_EyeShineColor ("Eye Shine Color", Color) = (0.63,1,0.08,1)
		_EyeShineIntensity ("Eye Shine Intensity", Range(0, 1)) = 0.05
		[Header(Color)] _BaseColor ("Base color", Color) = (1,0.98,0.95,1)
		_BaseMap ("Texture", 2D) = "white" {}
	}
	SubShader {
		Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }

		Pass
		{
			Blend One Zero
			ZWrite On
			Cull Back

			HLSLPROGRAM
			#pragma target 3.5
			#pragma multi_compile_fog
			#pragma multi_compile_instancing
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
			float _PlayerVolume;
			float _EyeSizeSurprise;
			float _PupilRatio;
			float _PupilRatioSurprise;
			float3 _PupilColor;
			float _PupilSize;
			float _PupilSizeSurprise;
			float3 _PupilRingColor;
			float _PupilRingSize;
			float _PupilRingSizeSurprise;
			float3 _EyeCornerColor;
			float _EyeCornerPosition;
			float _EyeCornerPositionSurprise;
			float _EyeCornerRange;
			float _EyeCornerPower;
			float3 _SpecularDir;
			float _SpecularPower;
			float _SpecularIntensity;
			float _SpecularEnhance;
			float _ReflectionFresnelPower;
			float _ReflectionIntensity;
			float _Roughness;
			float _FresnelHighlightPower;
			float4 _EyeShineColor;
			float _EyeShineIntensity;
			float _EyeShineSize;
			float _EyeShineSizeSurprise;
			float _EyeShineThreshold;
			float4 _BaseMap_ST;
			float4 _BaseColor;
		CBUFFER_END

			float EYE_EMISSION_INTENSITY;

			TEXTURE2D(_BaseMap);
			SAMPLER(sampler_BaseMap);

			struct Attributes
			{
				float4 positionOS : POSITION;
				float3 normalOS : NORMAL;
				float2 uv0 : TEXCOORD0;
				UNITY_VERTEX_INPUT_INSTANCE_ID
			};

			struct Varyings
			{
				float4 positionCS : SV_POSITION;
				float2 uv : TEXCOORD0;
				float3 positionOS : TEXCOORD1;
				float3 positionWS : TEXCOORD2;
				float3 normalOS : TEXCOORD3;
				float3 specularDirWS : TEXCOORD4;
				float fog : TEXCOORD5;
				UNITY_VERTEX_INPUT_INSTANCE_ID
				UNITY_VERTEX_OUTPUT_STEREO
			};

			// _PlayerVolume 0 = calm, 1 = loud: the eyes look surprised
			float Surprise(float calm, float surprised)
			{
				return lerp(calm, surprised, _PlayerVolume);
			}

			Varyings Vert(Attributes input)
			{
				Varyings output = (Varyings)0;
				UNITY_SETUP_INSTANCE_ID(input);
				UNITY_TRANSFER_INSTANCE_ID(input, output);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
				output.positionOS = input.positionOS.xyz * Surprise(1.0, _EyeSizeSurprise);
				output.positionWS = TransformObjectToWorld(output.positionOS);
				output.positionCS = TransformWorldToHClip(output.positionWS);
				output.uv = TRANSFORM_TEX(input.uv0, _BaseMap);
				output.normalOS = input.normalOS;
				output.specularDirWS = CameraRelativeDirection(_SpecularDir.xyz, GetWorldSpaceNormalizeViewDir(output.positionWS));
				output.fog = ComputeFogFactor(output.positionCS.z);
				return output;
			}

			float4 Frag(Varyings input) : SV_Target
			{
				UNITY_SETUP_INSTANCE_ID(input);
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
				float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
				float3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
				float ndv = saturate(dot(normalWS, viewDirWS));
				float3 luma = float3(0.2125, 0.7154, 0.0721);

				// light, both kinds are doubled in the original
				float3 diffuse = 2.0 * unity_LightData.z * saturate(dot(normalWS, _MainLightPosition.xyz)) * _MainLightColor.rgb;
				diffuse += max(SampleSH(normalWS), 0.0);
				float3 additional = 2.0 * AdditionalLights(input.positionWS, normalWS, false);

				// pupil and ring, drawn around the middle of the eye
				float ratio = Surprise(_PupilRatio, _PupilRatioSurprise);
				float2 position = input.positionOS.xz * 100.0 / float2(saturate(2.0 - ratio), saturate(ratio));
				float distanceSqr = dot(position, position);
				float pupil = step(distanceSqr, Surprise(_PupilSize, _PupilSizeSurprise));
				float ring = step(distanceSqr, Surprise(_PupilRingSize, _PupilRingSizeSurprise));
				float corner = saturate(input.positionOS.y * _EyeCornerRange * 100.0 + Surprise(_EyeCornerPosition, _EyeCornerPositionSurprise));
				corner = pow(corner, _EyeCornerPower);

				float3 albedo = lerp(_BaseColor.rgb, _PupilRingColor.rgb, ring);
				albedo = lerp(albedo, _PupilColor.rgb, pupil);
				albedo = lerp(albedo, _EyeCornerColor.rgb, corner);
				albedo *= SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;

				float3 halfDirWS = normalize(viewDirWS + input.specularDirWS);
				float specular = pow(saturate(saturate(dot(normalWS, halfDirWS)) * _SpecularIntensity + _SpecularEnhance), _SpecularPower);

				float fresnel = 1.0 - ndv;
				float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
				float3 reflection = GlossyEnvironmentReflection(reflect(-viewDirWS, normalWS), input.positionWS, _Roughness, 1.0, screenUV);
				reflection *= pow(saturate(fresnel + _ReflectionIntensity), _ReflectionFresnelPower) * _ReflectionIntensity;
				reflection += pow(fresnel, _FresnelHighlightPower);

				// in the dark the eyes shine back when a light hits them
				float darkness = saturate(1.0 - (dot(diffuse, luma) + _EyeShineThreshold)) / (1.0 - _EyeShineThreshold);
				float shine = darkness * step(distanceSqr, Surprise(_EyeShineSize, _EyeShineSizeSurprise)) * dot(additional, luma);

				float3 color = albedo * (additional * 0.12 + diffuse) + specular;
				color += reflection * (1.0 - corner);
				color += albedo * EYE_EMISSION_INTENSITY;
				color += shine * _EyeShineColor.rgb * _EyeShineIntensity;
				return float4(MixFog(color, input.fog), 1.0);
			}
			ENDHLSL
		}
	}
}
