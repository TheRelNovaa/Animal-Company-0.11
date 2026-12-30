using System;
using UnityEngine;

namespace AnimalCompany
{
	public class GameManager : MonoBehaviour
	{
		private static GameManager _instance;

		[SerializeField]
		private Transform _masterClientAOIOrigin;

		[SerializeField]
		[Header("Fall Detection")]
		private PlayerCollider _playerCollider1;

		[SerializeField]
		private Transform _respawnLocation1;

		[Header("Debug")]
		[SerializeField]
		private bool _isDebug;

		public static GameManager instance => _instance;

		public static bool isDebug => _instance != null && _instance._isDebug;

		public Transform masterClientAOIOrigin => _masterClientAOIOrigin;

		private void Awake()
		{
			Log.Info("GameManager Awake");
			if (_instance == null)
			{
				_instance = this;
			}
			else
			{
				Destroy(gameObject);
			}
			_playerCollider1.onPlayerCollisionEnter = (Action<PlayerController>)Delegate.Combine(_playerCollider1.onPlayerCollisionEnter, new Action<PlayerController>(OnPlayerCollisionEnter1));
		}

		private void OnDestroy()
		{
			_instance = null;
			_playerCollider1.onPlayerCollisionEnter = (Action<PlayerController>)Delegate.Remove(_playerCollider1.onPlayerCollisionEnter, new Action<PlayerController>(OnPlayerCollisionEnter1));
		}

		private void OnPlayerCollisionEnter1(PlayerController playerController)
		{
			playerController.Respawn(_respawnLocation1, true);
		}

		public static bool TrySpendMoney(int amount)
		{
			if (App.state.user.wallet.softCurrency < amount)
			{
				return false;
			}
			SubtractPlayerMoney(amount);
			return true;
		}

		public static void AddPlayerMoney(int amount)
		{
			if (amount >= 0)
			{
				App.ExecuteActionOrDelay(new SetUserSoftCurrencyAmountAction(App.state.user.wallet.softCurrency + amount));
				Analytics.Track("MoneyEarn", ("Amount", amount));
			}
		}

		private static void SubtractPlayerMoney(int amount)
		{
			if (amount >= 0)
			{
				App.ExecuteActionOrDelay(new SetUserSoftCurrencyAmountAction(App.state.user.wallet.softCurrency - amount));
				Analytics.Track("MoneySpend", ("Amount", amount));
			}
		}
	}
}
