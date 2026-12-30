using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AnimalCompany
{
	public class PlayerWatchView : MonoBehaviour
	{
		private static readonly int PROP_SLIDER_TALK_LEVEL = Shader.PropertyToID("_SliderTalkOn");

		private static readonly int PROP_SLIDER_BATTERY_LEVEL = Shader.PropertyToID("_BatteryLevel");

		private static readonly int PROP_SLIDER_HP_LEVEL = Shader.PropertyToID("_HPLevel");

		private static readonly int PROP_SLIDER_SIGNAL_STRENGTH = Shader.PropertyToID("_SignalStrength");

		private static readonly Color ACTIVE_COLOR = new Color(0f, 1f, 0.1f, 1f);

		private static readonly Color INACTIVE_COLOR = new Color(0f, 0.27f, 0.1f, 1f);

		private static readonly Color WARNING_COLOR = new Color(1f, 1f, 0.1f, 1f);

		private static readonly Color DANGER_COLOR = new Color(1f, 0.1f, 0.1f, 1f);

		private static readonly Vector3 SIZE_EXPANDED = new Vector3(2f, 2f, 2f);

		[SerializeField]
		private Transform _sizeTransform;

		[SerializeField]
		private MeshRenderer _renderer;

		[SerializeField]
		private TextMeshProUGUI _textMoney;

		[SerializeField]
		private Image _currencyIcon;

		[SerializeField]
		private TextMeshProUGUI _textChannel;

		[SerializeField]
		private TextMeshProUGUI _textChannelHeader;

		[SerializeField]
		private AudioSource _soundAlarm;

		[SerializeField]
		private Image _healthFill;

		[SerializeField]
		private Image _healthIcon;

		[SerializeField]
		private Image _lootFill;

		[SerializeField]
		private Image _lootIcon;

		[SerializeField]
		private Image _weightFill;

		[SerializeField]
		private Image _weightIcon;

		[SerializeField]
		private RectTransform _directionRoot;

		[SerializeField]
		private MapIconView _playerIconPrefab;

		[SerializeField]
		private Sprite _playerIconSprite;

		[SerializeField]
		private Sprite _playerDeadIconSprite;

		[SerializeField]
		private RectTransform _mapIconsRoot;

		[SerializeField]
		private RectTransform _moneyDisplayRoot;

		[SerializeField]
		private RectTransform _mapDisplayRoot;

		[SerializeField]
		private MapView _mapView;

		private IEnumerator _setMoneyTextAnimationCoroutine;

		private WaitForSeconds _waitForHalfSeconds = new WaitForSeconds(0.4f);

		private WaitForSeconds _waitForOneSecond = new WaitForSeconds(1f);

		public MapView mapView => _mapView;

		private void Update()
		{
			Vector3 forward = Vector3.forward;
			Vector3 up = -_directionRoot.parent.forward;
			Vector3.OrthoNormalize(ref up, ref forward);
			_directionRoot.rotation = Quaternion.SlerpUnclamped(_directionRoot.rotation, Quaternion.LookRotation(forward, up), Time.deltaTime * 5f);
		}

		private string GetMoneyText(int amount)
		{
			if (amount <= 10000)
			{
				return amount.ToString("N0");
			}
			return (amount / 1000).ToString("N1") + "K";
		}

		public void Initialize()
		{
			SetExpandSize(false);
			SetLED(false);
			SetBatteryLevel(1f);
			SetHPLevel(1f);
			SetSignalStrength(1f);
		}

		public void SetExpandSize(bool expand)
		{
			_sizeTransform.localScale = expand ? SIZE_EXPANDED : Vector3.one;
		}

		public void SetChannelText(int channel)
		{
			_textChannel.text = $"{channel}";
		}

		public void SetMoneyText(int amount)
		{
			_textMoney.text = $"{GetMoneyText(amount)}";
		}

		public void SetDisplay(PlayerWatch.WatchDisplay display)
		{
			if (display == PlayerWatch.WatchDisplay.Map)
			{
				_moneyDisplayRoot.gameObject.SetActive(false);
				_mapDisplayRoot.gameObject.SetActive(true);
			}
			else
			{
				_moneyDisplayRoot.gameObject.SetActive(true);
				_mapDisplayRoot.gameObject.SetActive(false);
			}
		}

		public void SetMoneyText(int amount, int amountPrev, bool animate)
		{
			if (amount > amountPrev && animate)
			{
				if (_setMoneyTextAnimationCoroutine != null)
				{
					StopCoroutine(_setMoneyTextAnimationCoroutine);
				}
				_setMoneyTextAnimationCoroutine = SetMoneyTextAnimationCoroutine(amount, amountPrev);
				StartCoroutine(_setMoneyTextAnimationCoroutine);
			}
			else
			{
				_textMoney.text = $"{GetMoneyText(amount)}";
			}
		}

		public void SetBackpackStatus(bool equipped, float fillAmount)
		{
			_lootIcon.color = equipped ? ACTIVE_COLOR : INACTIVE_COLOR;
			_lootFill.fillAmount = fillAmount;
		}

		public void SetWeight(float weightNormalized)
		{
			_weightFill.fillAmount = weightNormalized;
			if (weightNormalized > 0.75f)
			{
				_weightIcon.color = DANGER_COLOR;
				_weightFill.color = DANGER_COLOR;
			}
			else if (weightNormalized > 0.25f)
			{
				_weightIcon.color = WARNING_COLOR;
				_weightFill.color = WARNING_COLOR;
			}
			else
			{
				_weightIcon.color = ACTIVE_COLOR;
				_weightFill.color = ACTIVE_COLOR;
			}
		}

		private IEnumerator SetMoneyTextAnimationCoroutine(int amount, int amountPrev)
		{
			_soundAlarm.Play();
			SetLED(true);
			int diff = amount - amountPrev;
			string amountText = $"{GetMoneyText(amount)}";
			string diffAmountText = (diff > 0 ? "+" : "") + GetMoneyText(diff);
			_textMoney.text = diffAmountText;
			for (int repeatIndex = 0; repeatIndex < 5; repeatIndex++)
			{
				yield return _waitForOneSecond;
				_textMoney.enabled = false;
				_currencyIcon.enabled = false;
				yield return _waitForHalfSeconds;
				_textMoney.enabled = true;
				_currencyIcon.enabled = true;
				_textMoney.text = repeatIndex % 2 == 0 ? amountText : diffAmountText;
			}
			yield return _waitForOneSecond;
			SetLED(false);
		}

		public void SetLED(bool isOn)
		{
			_renderer.material.SetFloat(PROP_SLIDER_TALK_LEVEL, isOn ? 1f : 0f);
		}

		public void SetBatteryLevel(float level)
		{
			_renderer.material.SetFloat(PROP_SLIDER_BATTERY_LEVEL, level);
		}

		public void SetHPLevel(float level)
		{
			_healthFill.fillAmount = level;
			if (level < 0.6f)
			{
				_healthFill.color = WARNING_COLOR;
				_healthIcon.color = WARNING_COLOR;
			}
			else if (level < 0.2f)
			{
				_healthFill.color = DANGER_COLOR;
				_healthIcon.color = DANGER_COLOR;
			}
			else
			{
				_healthFill.color = ACTIVE_COLOR;
				_healthIcon.color = ACTIVE_COLOR;
			}
		}

		public void SetSignalStrength(float level)
		{
			_renderer.material.SetFloat(PROP_SLIDER_SIGNAL_STRENGTH, level);
		}
	}
}
