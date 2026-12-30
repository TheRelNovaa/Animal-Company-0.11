using System;
using TMPro;
using UnityEngine;

namespace AnimalCompany
{
	[RequireComponent(typeof(SlowHoverButton))]
	public class IAPCurrencyPackButton : MonoBehaviour
	{
		public string productID;

		public TextMeshProUGUI rewardText;

		public TextMeshProUGUI priceText;

		public Action<IAPCurrencyPackButton> onActivate;

		private SlowHoverButton _button;

		private void Awake()
		{
			_button = GetComponent<SlowHoverButton>();
			_button.OnActivate = (Action)Delegate.Combine(_button.OnActivate, new Action(HandleActivate));
		}

		private void OnDestroy()
		{
			_button.OnActivate = (Action)Delegate.Remove(_button.OnActivate, new Action(HandleActivate));
		}

		private void HandleActivate()
		{
			onActivate?.Invoke(this);
		}
	}
}
