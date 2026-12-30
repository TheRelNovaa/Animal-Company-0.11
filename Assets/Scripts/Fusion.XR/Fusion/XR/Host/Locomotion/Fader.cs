using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace Fusion.XR.Host.Locomotion
{
	public class Fader : MonoBehaviour
	{
		[Tooltip("The actual renderer to show/hide/fade")]
		[Header("Fader description")]
		public Renderer target;

		public Color fadeColor = Color.black;

		public float startFadeLevel;

		public string colorNameMaterialProperty = "_Color";

		[Header("Blink default durations")]
		public float blinkDurationIn = 0.1f;

		public float blinkDurationSpentIn = 0.1f;

		public float blinkDurationOut = 0.1f;

		private float fadeRequestId;

		private void Start()
		{
			target.transform.localPosition = new Vector3(0f, 0f, GetComponent<Camera>().nearClipPlane + 0.01f);
			SetFade(startFadeLevel);
		}

		[ContextMenu("Blink")]
		private void LaunchBlink()
		{
			StartCoroutine(Blink());
		}

		public IEnumerator Blink(float durationIn = -1f, float durationSpentIn = -1f, float durationOut = -1f)
		{
			if (durationIn == -1f)
			{
				durationIn = blinkDurationIn;
			}
			if (durationSpentIn == -1f)
			{
				durationSpentIn = blinkDurationSpentIn;
			}
			if (durationOut == -1f)
			{
				durationOut = blinkDurationOut;
			}
			yield return FadeIn(durationIn);
			yield return WaitBlinkDuration(durationSpentIn);
			yield return FadeOut(durationOut);
		}

		public IEnumerator WaitBlinkDuration(float durationSpentIn = -1f)
		{
			if (durationSpentIn == -1f)
			{
				durationSpentIn = blinkDurationSpentIn;
			}
			yield return new WaitForSeconds(durationSpentIn);
		}

		public void SetFade(float level)
		{
			target.material.SetColor(colorNameMaterialProperty, new Color(fadeColor.r, fadeColor.g, fadeColor.b, level));
			if (level == 0f)
			{
				target.gameObject.SetActive(false);
			}
			else if (!target.gameObject.activeSelf)
			{
				target.gameObject.SetActive(true);
			}
		}

		public IEnumerator Fade(float duration, float sourceAlpha = 1f, float targetAlpha = 0f)
		{
			float durationMS = duration * 1000f;
			float currentRequestId = Time.realtimeSinceStartup;
			fadeRequestId = currentRequestId;
			int elapsed = 0;
			int step = 10;
			float stepS = 0.01f;
			SetFade(sourceAlpha);
			while (elapsed < durationMS && currentRequestId == fadeRequestId)
			{
				SetFade(Mathf.Lerp(sourceAlpha, targetAlpha, elapsed / durationMS));
				yield return new WaitForSeconds(stepS);
				elapsed += step;
			}
			SetFade(targetAlpha);
		}

		public IEnumerator FadeOut(float duration = -1f)
		{
			if (duration == -1f)
			{
				duration = blinkDurationOut;
			}
			yield return Fade(duration, 1f, 0f);
		}

		public IEnumerator FadeIn(float duration = -1f)
		{
			if (duration == -1f)
			{
				duration = blinkDurationIn;
			}
			yield return Fade(duration, 0f, 1f);
		}

		public void AnimateFadeOut(float duration = -1f)
		{
			if (duration == -1f)
			{
				duration = blinkDurationOut;
			}
			if (isActiveAndEnabled)
			{
				StartCoroutine(FadeOut(duration));
			}
		}

		public void AnimateFadeIn(float duration = -1f)
		{
			if (duration == -1f)
			{
				duration = blinkDurationIn;
			}
			if (isActiveAndEnabled)
			{
				StartCoroutine(FadeIn(duration));
			}
		}
	}
}
