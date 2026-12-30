using SpatialSys.ObservableState;
using TMPro;
using UnityEngine;

namespace AnimalCompany
{
	public class WalletView : MonoBehaviour
	{
		public TextMeshProUGUI text;

		private void OnEnable()
		{
			App.RegisterObserver(OnWalletValueChanged, App.state.user.wallet.hardCurrency);
		}

		private void OnDisable()
		{
			App.DeregisterObserver(OnWalletValueChanged);
		}

		private void OnWalletValueChanged(StateChangedEventArgs args)
		{
			text.text = App.state.user.wallet.hardCurrency.value.ToString();
		}
	}
}
