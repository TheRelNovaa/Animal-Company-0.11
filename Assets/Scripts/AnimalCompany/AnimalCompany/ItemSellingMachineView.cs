using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using TMPro;
using UnityEngine;

namespace AnimalCompany
{
	public class ItemSellingMachineView : MonoBehaviour
	{
		private static readonly int PROP_USE_BULB_EFFECT = Shader.PropertyToID("_UseBulbEffect");

		private static readonly int PROP_BASE_COLOR = Shader.PropertyToID("_BaseColor");

		private static readonly int PROP_EMISSION_COLOR = Shader.PropertyToID("_EmissionColor");

		private const float BULB_EFFECT_DURATION = 1.5f;

		private const float DOOR_CLOSE_ANGLE = 0f;

		private static readonly float[] DOOR_OPEN_ANGLE = new float[] { 90f, 90f, 75f };

		private static readonly Color EMISSION_COLOR_OVERHEATED = new Color(0.08f, 0f, 0f, 1f);

		private Color[] _originalBaseColors;

		[SerializeField]
		private CollisionTrigger[] _itemTriggers;

		[SerializeField]
		private MeshRenderer[] _renderersExceptBulb;

		[SerializeField]
		private MeshRenderer _bulbRendererBase;

		[SerializeField]
		private MeshRenderer[] _bulbRenderers;

		[SerializeField]
		private Light[] _lights;

		[SerializeField]
		private RandomSFX _SFXbulb;

		[SerializeField]
		private RandomSFX _SFXdoorClose;

		[SerializeField]
		private RandomSFX _SFXdoorOpen;

		[SerializeField]
		private RandomSFX _SFXSell;

		[SerializeField]
		private Transform[] _doorTransforms;

		[SerializeField]
		private TextMeshPro[] _valueTexts;

		[SerializeField]
		private MeshRenderer[] _scrapIcons;

		private IEnumerator[] _bulbEffectCoroutines;

		private WaitForSeconds _bulbEffectWait = new WaitForSeconds(BULB_EFFECT_DURATION);

		private IEnumerator _itemSellAnimationCoroutine;

		private IEnumerator _showValueTextCoroutine;

		private WaitForSeconds _waitForHalfSeconds = new WaitForSeconds(0.4f);

		private WaitForSeconds _waitForOneSecond = new WaitForSeconds(1f);

		private WaitForSeconds _waitForFiveSeconds = new WaitForSeconds(5f);

		public bool isSellingInProgress => _itemSellAnimationCoroutine != null;

		private void Awake()
		{
			for (int i = 0; i < _valueTexts.Length; i++)
			{
				_valueTexts[i].enabled = false;
				_scrapIcons[i].enabled = false;
			}
			for (int i = 0; i < _lights.Length; i++)
			{
				_lights[i].enabled = false;
			}
			_bulbEffectCoroutines = new IEnumerator[_itemTriggers.Length];
			for (int i = 0; i < _itemTriggers.Length; i++)
			{
				_bulbEffectCoroutines[i] = null;
				switch (i)
				{
					case 0:
						_itemTriggers[i].onTriggerEnter += OnItemTrigger1Enter;
						break;
					case 1:
						_itemTriggers[i].onTriggerEnter += OnItemTrigger2Enter;
						break;
					case 2:
						_itemTriggers[i].onTriggerEnter += OnItemTrigger3Enter;
						break;
				}
			}
			_originalBaseColors = new Color[_renderersExceptBulb.Length];
			for (int i = 0; i < _renderersExceptBulb.Length; i++)
			{
				_originalBaseColors[i] = _renderersExceptBulb[i].material.GetColor(PROP_BASE_COLOR);
			}
		}

		private void OnItemTrigger1Enter(Collider col)
		{
			if (TriggerUtilities.TryGetItemFromCollider(col, out _))
			{
				PlayerBulbEffect(0);
			}
		}

		private void OnItemTrigger2Enter(Collider col)
		{
			if (TriggerUtilities.TryGetItemFromCollider(col, out _))
			{
				PlayerBulbEffect(1);
			}
		}

		private void OnItemTrigger3Enter(Collider col)
		{
			if (TriggerUtilities.TryGetItemFromCollider(col, out _))
			{
				PlayerBulbEffect(2);
			}
		}

		public void SetOverheatedColor(bool isOverheated)
		{
			Color color = isOverheated ? EMISSION_COLOR_OVERHEATED : Color.black;
			for (int i = 0; i < _renderersExceptBulb.Length; i++)
			{
				_renderersExceptBulb[i].material.SetColor(PROP_EMISSION_COLOR, color);
			}
		}

		public void SetExplodedColor(bool isExploded)
		{
			for (int i = 0; i < _renderersExceptBulb.Length; i++)
			{
				_renderersExceptBulb[i].material.SetColor(PROP_BASE_COLOR, isExploded ? _originalBaseColors[i] * 0.5f : _originalBaseColors[i]);
			}
		}

		private void PlayerBulbEffect(int bulbIndex)
		{
			SFXManager.PlaySFX(_SFXbulb, _itemTriggers[bulbIndex].transform.position, 1f);
			if (_bulbEffectCoroutines[bulbIndex] != null)
			{
				StopCoroutine(_bulbEffectCoroutines[bulbIndex]);
			}
			StartCoroutine(PlayBulbEffectCoroutine(bulbIndex));
		}

		private IEnumerator PlayBulbEffectCoroutine(int bulbIndex)
		{
			_bulbRendererBase.material.SetFloat(PROP_USE_BULB_EFFECT, 1f);
			_bulbRenderers[bulbIndex].material.SetFloat(PROP_USE_BULB_EFFECT, 1f);
			_lights[bulbIndex].enabled = true;
			yield return _bulbEffectWait;
			_bulbRenderers[bulbIndex].material.SetFloat(PROP_USE_BULB_EFFECT, 0f);
			_lights[bulbIndex].enabled = false;
			_bulbEffectCoroutines[bulbIndex] = null;
			if (Array.TrueForAll(_bulbEffectCoroutines, enumerator => enumerator == null))
			{
				_bulbRendererBase.material.SetFloat(PROP_USE_BULB_EFFECT, 0f);
			}
		}

		public void PlayItemSellAnimation(float closeDuration = 0.3f, float lightDuration = 2f, float openDuration = 0.3f, float randomWaitTime = 1.5f)
		{
			if (_itemSellAnimationCoroutine != null)
			{
				StopCoroutine(_itemSellAnimationCoroutine);
			}
			_itemSellAnimationCoroutine = PlayItemSellAnimationCoroutine(closeDuration, lightDuration, openDuration, randomWaitTime);
			StartCoroutine(_itemSellAnimationCoroutine);
		}

		private IEnumerator PlayItemSellAnimationCoroutine(float closeDuration, float lightDuration, float openDuration, float randomWaitTime)
		{
			foreach (IEnumerator coroutine in _bulbEffectCoroutines)
			{
				if (coroutine != null)
				{
					StopCoroutine(coroutine);
				}
			}
			float lightIntensity = _lights[0].intensity;
			foreach (Light light in _lights)
			{
				light.enabled = false;
			}
			_bulbRendererBase.material.SetFloat(PROP_USE_BULB_EFFECT, 1f);
			foreach (MeshRenderer bulbRenderer in _bulbRenderers)
			{
				bulbRenderer.material.SetFloat(PROP_USE_BULB_EFFECT, 1f);
			}
			SFXManager.PlaySFX(_SFXdoorClose, transform.position, 1f);
			float elapsedTime = closeDuration;
			while (elapsedTime > 0f)
			{
				elapsedTime -= Time.deltaTime;
				float t = 1f - elapsedTime / closeDuration;
				for (int i = 0; i < _doorTransforms.Length; i++)
				{
					t = 1f - Mathf.Pow(1f - t, 3f);
					_doorTransforms[i].localEulerAngles = new Vector3(Mathf.Lerp(DOOR_OPEN_ANGLE[i], DOOR_CLOSE_ANGLE, t), 0f, 0f);
				}
				yield return null;
			}
			SFXManager.PlaySFX(_SFXSell, transform.position, 1f);
			foreach (Light light in _lights)
			{
				light.enabled = true;
				light.intensity = 0f;
			}
			elapsedTime = lightDuration;
			while (elapsedTime > 0f)
			{
				elapsedTime -= Time.deltaTime;
				float t = (1f - elapsedTime / lightDuration) * 2f - 1f;
				foreach (Light light in _lights)
				{
					light.intensity = lightIntensity * (1f - t * t * t * t);
				}
				yield return null;
			}
			foreach (Light light in _lights)
			{
				light.enabled = false;
				light.intensity = lightIntensity;
			}
			_bulbRendererBase.material.SetFloat(PROP_USE_BULB_EFFECT, 0f);
			foreach (MeshRenderer bulbRenderer in _bulbRenderers)
			{
				bulbRenderer.material.SetFloat(PROP_USE_BULB_EFFECT, 0f);
			}
			yield return new WaitForSeconds(randomWaitTime);
			SFXManager.PlaySFX(_SFXdoorOpen, transform.position, 1f);
			elapsedTime = openDuration;
			while (elapsedTime > 0f)
			{
				elapsedTime -= Time.deltaTime;
				float t = 1f - elapsedTime / openDuration;
				for (int i = 0; i < _doorTransforms.Length; i++)
				{
					t = 1f - Mathf.Pow(1f - t, 3f);
					_doorTransforms[i].localEulerAngles = new Vector3(Mathf.Lerp(DOOR_CLOSE_ANGLE, DOOR_OPEN_ANGLE[i], t), 0f, 0f);
				}
				yield return null;
			}
		}

		public void PlayValueTextAnimation(int value)
		{
			if (_showValueTextCoroutine != null)
			{
				StopCoroutine(_showValueTextCoroutine);
			}
			_showValueTextCoroutine = ShowValueTextCoroutine(value);
			StartCoroutine(_showValueTextCoroutine);
		}

		public void StopValueTextAnimation()
		{
			if (_showValueTextCoroutine == null)
			{
				return;
			}
			StopCoroutine(_showValueTextCoroutine);
			_showValueTextCoroutine = null;
			for (int i = 0; i < _valueTexts.Length; i++)
			{
				_valueTexts[i].enabled = false;
				_scrapIcons[i].enabled = false;
			}
		}

		private IEnumerator ShowValueTextCoroutine(int value)
		{
			for (int i = 0; i < _valueTexts.Length; i++)
			{
				_valueTexts[i].enabled = true;
				_scrapIcons[i].enabled = true;
			}
			string valueText = "";
			float elapsedTime = 0f;
			while (elapsedTime < 1f)
			{
				elapsedTime += Time.deltaTime * 0.5f;
				int currentValue = elapsedTime > 1f ? value : (int)((1f - Mathf.Pow(1f - elapsedTime, 4f)) * value);
				valueText = currentValue.ToString("N0");
				for (int i = 0; i < _valueTexts.Length; i++)
				{
					_valueTexts[i].text = valueText;
				}
				yield return null;
				yield return null;
			}
			int repeatPrev = 1;
			for (int repeatIndex = 0; repeatIndex < 5; repeatIndex++)
			{
				yield return _waitForOneSecond;
				for (int i = 0; i < _valueTexts.Length; i++)
				{
					_valueTexts[i].enabled = false;
					_scrapIcons[i].enabled = false;
				}
				yield return _waitForHalfSeconds;
				string text = GetRepeatString(valueText, repeatPrev);
				for (int i = 0; i < _valueTexts.Length; i++)
				{
					_valueTexts[i].enabled = true;
					_valueTexts[i].text = text;
					_scrapIcons[i].enabled = true;
				}
			}
			yield return _waitForFiveSeconds;
			for (int i = 0; i < _valueTexts.Length; i++)
			{
				_valueTexts[i].enabled = false;
				_scrapIcons[i].enabled = false;
			}
		}

		private int GetRandomValue(int min, int max, int prev)
		{
			int value;
			do
			{
				value = UnityEngine.Random.Range(min, max);
			}
			while (value == prev);
			return value;
		}

		private string GetRepeatString(string str, int repeat)
		{
			string result = "";
			for (int i = repeat; i > 0; i--)
			{
				result += i != 1 ? str + " " : str;
			}
			return result;
		}
	}
}
