using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using SpatialSys.CommandLib;
using SpatialSys.ObservableState;
using TMPro;
using UnityEngine;

namespace AnimalCompany
{
	public class AnimalLabIAPBundleManager : MonoBehaviour
	{
		public string productID;

		public string inventoryItemID;

		public SlowHoverButton purchaseButton;

		public GameObject ownedMessage;

		public TextMeshProUGUI timerText;

		public TextMeshPro bigTimerText;

		private CommandHandle _purchaseCommandHandle = CommandHandle.Default;

		private static readonly DateTime EXPIRED_DATETIME = new DateTime(2024, 10, 4, 17, 0, 0, DateTimeKind.Unspecified);

		private void Start()
		{
			purchaseButton.OnActivate = (Action)Delegate.Combine(purchaseButton.OnActivate, new Action(TryPurchase));
			SetOwned(false);
			App.RegisterObserver(HandleUserInventoryUpdated, App.state.user.inventory);
			StartCoroutine(CountdownTimer());
		}

		private void OnDestroy()
		{
			App.DeregisterObserver(HandleUserInventoryUpdated);
		}

		private void HandleUserInventoryUpdated(StateChangedEventArgs args)
		{
			SetOwned(AvatarItemUtil.IsItemOwned(inventoryItemID));
		}

		private void SetOwned(bool owned)
		{
			ownedMessage.SetActive(owned);
			purchaseButton.gameObject.SetActive(!owned);
		}

		private void TryPurchase()
		{
			if (!_purchaseCommandHandle.hasFinalized)
			{
				Log.Error("IAPCurrencyPacksManager.TryPurchase: Purchase already in progress");
				return;
			}
			_purchaseCommandHandle = App.ExecuteCommand(ProductCommands.PurchaseProduct(productID));
		}

		private IEnumerator CountdownTimer()
		{
			while (true)
			{
				TimeSpan timeLeft = EXPIRED_DATETIME - DateTime.UtcNow;
				string text;
				if (timeLeft.TotalSeconds <= 0.0)
				{
					text = "No longer available";
				}
				else if (timeLeft.TotalDays > 1.0)
				{
					text = string.Format("{0}d {1:D2}:{2:D2}:{3:D2}", (int)timeLeft.TotalDays, timeLeft.Hours, timeLeft.Minutes, timeLeft.Seconds);
				}
				else if (timeLeft.TotalHours > 1.0)
				{
					text = string.Format("{0:D2}:{1:D2}:{2:D2}", timeLeft.Hours, timeLeft.Minutes, timeLeft.Seconds);
				}
				else
				{
					text = string.Format("{0:D2}:{1:D2}", timeLeft.Minutes, timeLeft.Seconds);
				}
				if (timerText != null)
				{
					timerText.text = "Available for " + text;
				}
				if (bigTimerText != null)
				{
					bigTimerText.text = text;
				}
				yield return 1f;
			}
		}
	}
}
