using System;
using SpatialSys.CommandLib;
using SpatialSys.ObservableState;
using UnityEngine;

namespace AnimalCompany
{
	public class IAPCurrencyPacksManager : MonoBehaviour
	{
		public IAPCurrencyPackButton[] currencyPackButtons;

		private CommandHandle _purchaseCommandHandle = CommandHandle.Default;

		private void Awake()
		{
			App.RegisterObserver(HandleProductsUpdated, App.state.products.all);
			foreach (IAPCurrencyPackButton button in currencyPackButtons)
			{
				button.onActivate = (Action<IAPCurrencyPackButton>)Delegate.Combine(button.onActivate, new Action<IAPCurrencyPackButton>(TryPurchase));
			}
		}

		private void OnDestroy()
		{
			App.DeregisterObserver(HandleProductsUpdated);
		}

		private void HandleProductsUpdated(StateChangedEventArgs args)
		{
			ProductsState products = App.state.products;
			foreach (IAPCurrencyPackButton button in currencyPackButtons)
			{
				if (products.all.TryGetValue(button.productID, out ProductState product))
				{
					button.rewardText.text = product.rewardHard.value.ToString();
					button.priceText.text = product.formattedPrice.value;
				}
			}
		}

		private void TryPurchase(IAPCurrencyPackButton btn)
		{
			if (!_purchaseCommandHandle.hasFinalized)
			{
				Log.Error("IAPCurrencyPacksManager.TryPurchase: Purchase already in progress");
				return;
			}
			_purchaseCommandHandle = App.ExecuteCommand(ProductCommands.PurchaseProduct(btn.productID));
		}
	}
}
