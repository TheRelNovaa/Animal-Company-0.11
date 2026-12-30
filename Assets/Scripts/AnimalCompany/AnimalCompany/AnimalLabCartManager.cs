using System.Linq;
using System.Collections.Generic;
using SpatialSys.CommandLib;
using SpatialSys.ObservableState;
using TMPro;
using UnityEngine;

namespace AnimalCompany
{
	public class AnimalLabCartManager : MonoBehaviour
	{
		private const string SMALL_CURRENCY_PACK_ID = "CURRENCY_SMALL";

		private const string MEDIUM_CURRENCY_PACK_ID = "CURRENCY_MEDIUM";

		private const string LARGE_CURRENCY_PACK_ID = "CURRENCY_LARGE";

		private CommandHandle _cartPurchaseHandle;

		private CommandHandle _currencyPurchaseHandle;

		private bool purchaseInProgress;

		public AnimalLabCartEntry cartEntryPrefab;

		public Transform cartEntryContainer;

		public SlowHoverButton spawnButton;

		public SlowHoverButton purchaseAndSpawnButton;

		public SlowHoverButton notEnoughCurrencyButton;

		public TextMeshProUGUI cartTotalText;

		public GameObject purchaseInProgressParent;

		public TextMeshProUGUI purchaseInProgressText;

		private int cartTotalCost;

		private HashSet<AvatarItemState> cartItems = new HashSet<AvatarItemState>();

		private List<AnimalLabCartEntry> cartEntries = new List<AnimalLabCartEntry>();

		private void Awake()
		{
			spawnButton.OnActivate += AttemptCheckout;
			purchaseAndSpawnButton.OnActivate += AttemptCheckout;
			notEnoughCurrencyButton.OnActivate += AttemptPurchaseMoreCurrency;
		}

		private void OnEnable()
		{
			App.RegisterObserver(OnWalletValueChanged, App.state.user.wallet);
			cartItems = AvatarItemUtil.GetItemsToPurchaseForDraftAvatar();
			UpdateCartUI();
		}

		private void OnDisable()
		{
			App.DeregisterObserver(OnWalletValueChanged);
		}

		private void OnWalletValueChanged(StateChangedEventArgs args)
		{
			UpdateCartUI();
		}

		public void RecalculateCart()
		{
			cartItems = AvatarItemUtil.GetItemsToPurchaseForDraftAvatar();
			UpdateCartUI();
		}

		private void UpdateCartUI()
		{
			for (int i = cartEntries.Count; i < cartItems.Count; i++)
			{
				cartEntries.Add(Instantiate(cartEntryPrefab, cartEntryContainer));
			}
			cartTotalCost = 0;
			bool hasInvalidItem = false;
			for (int i = 0; i < cartEntries.Count; i++)
			{
				if (i >= cartItems.Count)
				{
					cartEntries[i].gameObject.SetActive(false);
					continue;
				}
				cartEntries[i].gameObject.SetActive(true);
				AvatarItemState item = cartItems.ElementAt(i);
				cartTotalCost += item.hardPrice;
				cartEntries[i].nameText.text = item.name.value;
				cartEntries[i].costText.text = item.hardPrice.value == 0 ? "free" : item.hardPrice.value.ToString();
				if (AvatarItemUtil.IsItemUnownedProduct(item.id.value))
				{
					cartEntries[i].costText.text = "ERR";
					cartEntries[i].SetColor(true);
					hasInvalidItem = true;
				}
				else
				{
					cartEntries[i].SetColor(false);
				}
			}
			cartTotalText.text = cartTotalCost.ToString();
			bool hasItems = cartItems.Count > 0;
			bool canAfford = App.state.user.wallet.hardCurrency >= cartTotalCost;
			spawnButton.gameObject.SetActive(!hasInvalidItem && !hasItems && !purchaseInProgress);
			purchaseAndSpawnButton.gameObject.SetActive(!hasInvalidItem && hasItems && canAfford && !purchaseInProgress);
			notEnoughCurrencyButton.gameObject.SetActive(!hasInvalidItem && !canAfford && hasItems && !purchaseInProgress);
			purchaseInProgressParent.SetActive(purchaseInProgress);
		}

		private void AttemptPurchaseMoreCurrency()
		{
			if ((_currencyPurchaseHandle != null && !_currencyPurchaseHandle.hasFinalized) || (_cartPurchaseHandle != null && !_cartPurchaseHandle.hasFinalized))
			{
				return;
			}
			int missingCurrency = cartTotalCost - App.state.user.wallet.hardCurrency;
			string productID = LARGE_CURRENCY_PACK_ID;
			if (missingCurrency <= 2200)
			{
				productID = MEDIUM_CURRENCY_PACK_ID;
			}
			if (missingCurrency <= 1000)
			{
				productID = SMALL_CURRENCY_PACK_ID;
			}
			_cartPurchaseHandle = App.ExecuteCommand(ProductCommands.PurchaseProduct(productID));
		}

		private void AttemptCheckout()
		{
			if ((_currencyPurchaseHandle != null && !_currencyPurchaseHandle.hasFinalized) || (_cartPurchaseHandle != null && !_cartPurchaseHandle.hasFinalized))
			{
				return;
			}
			purchaseInProgress = true;
			purchaseInProgressParent.SetActive(true);
			purchaseInProgressText.text = cartTotalCost < 1 ? "Confirming Spawn..." : "Confirming Purchase...";
			spawnButton.gameObject.SetActive(false);
			purchaseAndSpawnButton.gameObject.SetActive(false);
			notEnoughCurrencyButton.gameObject.SetActive(false);
			_cartPurchaseHandle = App.ExecuteCommand(Commands.Sequence(AnimalLabCartCommands.PurchaseAndSpawnDraftAvatar(), Commands.Do(() => OnPurchaseComplete())));
		}

		private void OnPurchaseComplete()
		{
			purchaseInProgress = false;
			purchaseInProgressParent.SetActive(false);
			cartItems = AvatarItemUtil.GetItemsToPurchaseForDraftAvatar();
			UpdateCartUI();
		}
	}
}
