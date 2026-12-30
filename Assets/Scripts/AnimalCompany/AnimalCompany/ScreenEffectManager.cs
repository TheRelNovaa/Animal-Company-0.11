using System.Linq;
using UnityEngine.Rendering;
using System.Reflection;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace AnimalCompany
{
	public class ScreenEffectManager : MonoBehaviour
	{
		public class FadeData
		{
			public float opacity;

			public float duration = 0.5f;

			public Action callbackEvent;

			public FadeData(float opacity, float duration, Action callbackEvent)
			{
				this.opacity = opacity;
				this.duration = duration;
				this.callbackEvent = callbackEvent;
			}
		}

		private static readonly int PROP_FADE_OPACITY = Shader.PropertyToID("_OpacityFade");

		private static readonly int PROP_FADE_COLOR = Shader.PropertyToID("_ColorFade");

		private static readonly int PROP_HIT_OPACITY = Shader.PropertyToID("_OpacityHit");

		private static readonly int PROP_HIT_COLOR = Shader.PropertyToID("_ColorHit");

		private static ScreenEffectManager _instance;

		[Header("References")]
		[SerializeField]
		private Material _passMaterial;

		private ScriptableRendererFeature _fullScreenPassRendererFeature;

		private bool _isInitialized;

		[Header("Fade")]
		private Queue<FadeData> _fadeOpacityDatas = new Queue<FadeData>();

		private float _fadeOpacity;

		private float _fadeTimer;

		[Header("Hit")]
		private float _hitOpacity;

		private const float HIT_EFFECT_DURATION = 0.15f;

		private void Awake()
		{
			if (_instance != null)
			{
				Destroy(gameObject);
				return;
			}
			_instance = this;
			ScriptableRenderer renderer = ((UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline).GetRenderer(0);
			PropertyInfo property = typeof(ScriptableRenderer).GetProperty("rendererFeatures", BindingFlags.Instance | BindingFlags.NonPublic);
			foreach (ScriptableRendererFeature rendererFeature in (List<ScriptableRendererFeature>)property.GetValue(renderer))
			{
				if (rendererFeature.GetType() == typeof(FullScreenPassRendererFeature))
				{
					_fullScreenPassRendererFeature = rendererFeature;
					_isInitialized = true;
					break;
				}
			}
			_fullScreenPassRendererFeature.SetActive(false);
		}

		private void OnDestroy()
		{
			if (_instance == this)
			{
				_instance = null;
			}
		}

		private void Update()
		{
			bool isActive = _fadeOpacityDatas.Count > 0 || _fadeOpacity > 0f || _hitOpacity > 0f;
			if (_fullScreenPassRendererFeature.isActive != isActive)
			{
				_fullScreenPassRendererFeature.SetActive(isActive);
			}
			if (_isInitialized)
			{
				UpdateFade();
				UpdateHit();
			}
		}

		private void UpdateFade()
		{
			if (_fadeOpacityDatas.Count < 1)
			{
				return;
			}
			FadeData fadeData = _fadeOpacityDatas.Peek();
			if (_fadeTimer >= fadeData.duration)
			{
				_fadeTimer = 0f;
				_fadeOpacity = fadeData.opacity;
				fadeData.callbackEvent?.Invoke();
				_fadeOpacityDatas.Dequeue();
			}
			else
			{
				_fadeTimer += Time.deltaTime;
				_fadeOpacity = Mathf.MoveTowards(_fadeOpacity, fadeData.opacity, Time.deltaTime / fadeData.duration);
			}
			_passMaterial.SetFloat(PROP_FADE_OPACITY, _fadeOpacity);
		}

		private void UpdateHit()
		{
			if (_hitOpacity > 0f)
			{
				_hitOpacity = Mathf.Max(0f, _hitOpacity - Time.deltaTime / HIT_EFFECT_DURATION);
				_passMaterial.SetFloat(PROP_HIT_OPACITY, _hitOpacity);
			}
		}

		public static void PlayerHit()
		{
			_instance._hitOpacity = 1f;
			_instance._passMaterial.SetFloat(PROP_HIT_OPACITY, 1f);
		}

		public static void FadeInOut(float durationFadeIn = 0.5f, float durationHold = 0.1f, float durationFadeOut = 0.5f, Action callbackEventFadeIn = null, Action callbackEventBeforeFadeOut = null, Action callbackEventFadeOut = null, bool forceUpdate = true)
		{
			if (forceUpdate)
			{
				_instance._fadeOpacityDatas.Clear();
				_instance._fadeOpacity = 0f;
			}
			SetFadeInternal(1f, durationFadeIn, callbackEventFadeIn);
			SetFadeInternal(1f, durationHold, callbackEventBeforeFadeOut);
			SetFadeInternal(0f, durationFadeOut, callbackEventFadeOut);
		}

		public static void FadeIn(float duration = 0.5f, Action callbackEvent = null, bool forceUpdate = true)
		{
			if (forceUpdate)
			{
				_instance._fadeOpacityDatas.Clear();
				_instance._fadeOpacity = 0f;
			}
			if (_instance._fadeOpacity != 1f)
			{
				SetFadeInternal(1f, duration, callbackEvent);
			}
		}

		public static void FadeOut(float duration = 0.5f, Action callbackEvent = null, bool forceUpdate = true)
		{
			if (forceUpdate)
			{
				_instance._fadeOpacityDatas.Clear();
				_instance._fadeOpacity = 1f;
			}
			if (_instance._fadeOpacity != 0f)
			{
				SetFadeInternal(0f, duration, callbackEvent);
			}
		}

		private static void SetFadeInternal(float opacity, float duration = 0.5f, Action callbackEvent = null)
		{
			_instance._fadeOpacityDatas.Enqueue(new FadeData(opacity, duration, callbackEvent));
		}

		public static void SetFadeColor(Color color)
		{
			_instance._passMaterial.SetColor(PROP_FADE_COLOR, color);
		}
	}
}
