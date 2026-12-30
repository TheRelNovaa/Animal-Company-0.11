Shader "WalkieTalkieShader" {
	Properties {
		[Header(Test)] [Space(5)] _TestSlider ("Test Slider", Range(0, 1)) = 0.5
		_TestValue ("Test Value", Float) = 1
		[Header(Surface)] [Space(5)] _BaseColor ("Base color", Color) = (1,1,1,1)
		_BaseMap ("Texture", 2D) = "white" {}
		[Header(Emission)] [Space(5)] [HDR] _EmissionColor ("Emission Color", Color) = (0,0,0,1)
		_EmissionMap ("Screen Texture", 2D) = "black" {}
		[Header(Screen)] [Space(5)] _SliderTalkOn ("Talk On", Range(0, 1)) = 0
		_BatteryLevel ("Battery Level", Range(0, 1)) = 1
		_HPLevel ("HP Level", Range(0, 1)) = 1
		_SignalStrength ("Signal Strength", Range(0, 1)) = 1
		_SignalAnimSpeed ("Signal Animation Speed", Float) = 2
		_SignalAnimFreq ("Signal Animation Frequency", Float) = 12
		[Header(Normal)] [Space(5)] [Normal] _BumpMap ("Normal Map", 2D) = "bump" {}
		_BumpScale ("Scale", Float) = 2
		[Header(Outline)] [Space(5)] [Toggle(USE_OUTLINE)] _UseOutline ("Use Outline", Float) = 1
		_OutlineColor ("Outline Color", Color) = (0,0,0,1)
		_OutlineWidth ("Outline Width", Float) = 2
		_OutlineWidthMax ("Outline Width Max (Pixel)", Float) = 16
		_OutlineThreshold ("Outline Threshold", Range(0.0001, 0.002)) = 0.0015
		[Header(Ligne claire)] [Space(5)] [KeywordEnum(UV1, UV2, Triplanar, ScreenSpace)] _TextureMode ("Texture Mode", Float) = 2
		[KeywordEnum(OS, WS)] _TriplanarSpace ("Triplanar Space", Float) = 0
		_LineTex ("Line Texture", 2D) = "white" {}
		_LineTexTile ("Line Texture Tile", Float) = 4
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
			#pragma shader_feature_local_fragment USE_OUTLINE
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
			float4 _BaseMap_ST;
			float4 _EmissionMap_ST;
			float4 _BaseColor;
			float _BumpScale;
			float3 _EmissionColor;
			float _SliderTalkOn;
			float _BatteryLevel;
			float _HPLevel;
			float _SignalStrength;
			float _SignalAnimSpeed;
			float _SignalAnimFreq;
			float _LineTexTile;
			float3 _OutlineColor;
			float _OutlineWidth;
			float _OutlineWidthMax;
			float _OutlineThreshold;
			float _TestSlider;
			float _TestValue;
			float _UseOutline;
			float _TextureMode;
			float _TriplanarSpace;
			float _BlendSrc;
			float _BlendDst;
		CBUFFER_END

			TEXTURE2D(_BaseMap);
			SAMPLER(sampler_BaseMap);
			TEXTURE2D(_EmissionMap);
			SAMPLER(sampler_EmissionMap);
			TEXTURE2D(_BumpMap);
			SAMPLER(sampler_BumpMap);
			TEXTURE2D(_LineTex);
			SAMPLER(sampler_LineTex);

			struct Attributes
			{
				float4 positionOS : POSITION;
				float3 normalOS : NORMAL;
				float4 tangentOS : TANGENT;
				float2 uv0 : TEXCOORD0;
				float2 uv1 : TEXCOORD1;
				float2 uv2 : TEXCOORD2;
				UNITY_VERTEX_INPUT_INSTANCE_ID
			};

			struct Varyings
			{
				float4 positionCS : SV_POSITION;
				float2 uvBase : TEXCOORD0;
				float4 uvEmissionLine : TEXCOORD1;
				float2 uv2 : TEXCOORD2;
				float3 positionWS : TEXCOORD3;
				float3 positionOS : TEXCOORD4;
				float3 normalWS : TEXCOORD5;
				float4 screenPosition : TEXCOORD6;
				float4 shadowCoord : TEXCOORD7;
				float3 misc : TEXCOORD8;             // x = distance to the object, y = fog, z = tangent sign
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
				output.uvBase = TRANSFORM_TEX(input.uv0, _BaseMap);
				output.uvEmissionLine = float4(TRANSFORM_TEX(input.uv1, _EmissionMap), input.uv0);
				output.uv2 = input.uv2;
				output.screenPosition = ComputeScreenPos(output.positionCS);
				output.shadowCoord = TransformWorldToShadowCoord(output.positionWS);
				output.misc = float3(DistanceToObject(), ComputeFogFactor(output.positionCS.z), GetOddNegativeScale() * input.tangentOS.w);
				return output;
			}

			float4 Frag(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
			{
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
				float3 meshNormalWS = input.normalWS * IS_FRONT_VFACE(face, 1.0, -1.0);
				float3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uvBase), _BumpScale);
				float3 normalWS = BumpToWorld(normalTS, meshNormalWS, input.misc.z);

				// uv2 is split into quarters: bottom left, top left (talk light) and top right (signal waves)
				float2 low = step(input.uv2, 0.5);
				float2 high = step(0.5, input.uv2);
				float bottomLeft = low.x * low.y;
				float topLeft = low.x * high.y;
				float waves = high.x * high.y * saturate((input.uv2.y - 0.5) * 2.0);
				waves *= waves;

				// light
				float3 light = saturate(dot(normalWS, _MainLightPosition.xyz)) * unity_LightData.z * _MainLightColor.rgb;
				light += AdditionalLights(input.positionWS, normalWS, false);
				light *= 1.0 - bottomLeft;
				light += max(SampleSH(normalWS), 0.0);

				// screen: r = signal bars, g = battery bars, b = health, a = text
				float4 screen = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, input.uvEmissionLine.xy);
				float signal = step(1.0 - (_SignalStrength - 0.1), screen.r);
				float battery = step(1.0 - (_BatteryLevel - 0.1), screen.g);
				float health = step(max(1.0 - (_HPLevel + 0.05), 0.05), screen.b);
				float text = screen.a * saturate((input.uvEmissionLine.y <= 0.4 ? -1.0 : 0.0) + _SliderTalkOn + 1.02);
				float idle = text + signal + battery;
				float wave = max(sin((waves - _Time.y * _SignalAnimSpeed) * _SignalAnimFreq), 0.0);
				float talking = idle + topLeft + wave * waves;
				float3 emission = lerp(idle, talking * saturate(_EmissionColor.rgb), _SliderTalkOn);
				emission += health * float3(1.0, 0.0, 0.1);

				// low health: slow red blinking
				float missingHealth = 1.0 - _HPLevel;
				float blink = lerp(sin(missingHealth * _Time.w * 6.0) * 0.5 + 0.5, 1.0, _HPLevel);
				emission += bottomLeft * missingHealth * float3(0.05, 0.0, 0.005) * blink;

				#ifdef _TEXTUREMODE_UV1
				float4 lines = SAMPLE_TEXTURE2D(_LineTex, sampler_LineTex, input.uvEmissionLine.zw * _LineTexTile);
				#else
				float4 lines = SAMPLE_TRIPLANAR(_LineTex, sampler_LineTex, input.positionOS * _LineTexTile, TriplanarWeights(normalWS));
				#endif
				float shadow = MainLightRealtimeShadow(input.shadowCoord);
				float4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uvBase) * _BaseColor;
				float3 color = albedo.rgb * light * Hatching(lines, light * shadow, 4.0);

				#ifdef USE_OUTLINE
				float edge = DepthEdge(input.screenPosition.xy / input.screenPosition.w, min(input.misc.x * _OutlineWidth, _OutlineWidthMax));
				color = lerp(color, _OutlineColor.rgb, step(_OutlineThreshold, edge));
				#endif

				color = (color + emission) * (1.0 - bottomLeft);
				return float4(MixFog(color, input.misc.y), albedo.a);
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
			float4 _BaseMap_ST;
			float4 _EmissionMap_ST;
			float4 _BaseColor;
			float _BumpScale;
			float3 _EmissionColor;
			float _SliderTalkOn;
			float _BatteryLevel;
			float _HPLevel;
			float _SignalStrength;
			float _SignalAnimSpeed;
			float _SignalAnimFreq;
			float _LineTexTile;
			float3 _OutlineColor;
			float _OutlineWidth;
			float _OutlineWidthMax;
			float _OutlineThreshold;
			float _TestSlider;
			float _TestValue;
			float _UseOutline;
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
			float4 _BaseMap_ST;
			float4 _EmissionMap_ST;
			float4 _BaseColor;
			float _BumpScale;
			float3 _EmissionColor;
			float _SliderTalkOn;
			float _BatteryLevel;
			float _HPLevel;
			float _SignalStrength;
			float _SignalAnimSpeed;
			float _SignalAnimFreq;
			float _LineTexTile;
			float3 _OutlineColor;
			float _OutlineWidth;
			float _OutlineWidthMax;
			float _OutlineThreshold;
			float _TestSlider;
			float _TestValue;
			float _UseOutline;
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
