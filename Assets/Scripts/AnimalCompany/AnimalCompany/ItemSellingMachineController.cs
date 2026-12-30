using System.Linq;
using System.Collections.Generic;
using Fusion;
using UnityEngine;
using UnityEngine.Scripting;

namespace AnimalCompany
{
	public class ItemSellingMachineController : NetworkBehaviour
	{
		private const int BUTTON_COUNT = 11;

		private const float BUTTON_RESET_TIME = 5f;

		private const float ANIMATION_TOTAL_DURATION = 4.3f;

		private const float ANIMATION_DURATION_TO_SELL_ITEM = 1.8f;

		private const float ANIMATION_DURATION_CLOSE_DOOR = 0.3f;

		private const float ANIMATION_DURATION_LIGHT_EFFECT = 3f;

		private const float ANIMATION_DURATION_OPEN_DOOR = 1f;

		private const float ANIMATION_DELAY_MIN = 2f;

		private const float ANIMATION_DELAY_MAX = 5f;

		private const float HEAT_TO_EXPLOSION = 100f;

		private const float HEAT_REDUCTION_PER_SECOND = 1f;

		private const int MIN_ANIMATION_TO_EXPLOSION = 4;

		private const float HEAT_PER_ANIMATION = 27.325f;

		private const float HEAT_PER_BUTTON_PRESS = 0.7f;

		private const float TIME_TO_RECOVER_AFTER_EXPLOSION = 5f;

		private static readonly Vector3 CAPSULE_POSITION = new Vector3(0f, 3.3f, 0f);

		private const float CAPSULE_RADIUS = 0.8f;

		private const float CAPSULE_HEIGHT = 5.6f;

		[SerializeField]
		[Header("References")]
		private ItemSellingMachineView _view;

		[SerializeField]
		private ItemSellingMachineButtonView[] _buttonViewsGroup0 = new ItemSellingMachineButtonView[12];

		[SerializeField]
		private RandomSFX[] _keyPressSFXs;

		[SerializeField]
		[Header("Explosion")]
		private Transform _explosionRoot;

		[SerializeField]
		private Explosion _explosionPrefab;

		[SerializeField]
		private RandomSFX _SFXoverheat;

		[SerializeField]
		private RandomSFX _SFXexplosion;

		private HashSet<GrabbableItem> _itemsInMachine = new HashSet<GrabbableItem>();

		private const string HIT_NAME_SELLING = "ItemSellingMachine";

		[Networked]
		public bool isSellingInProgress { get; private set; }

		[Networked]
		[OnChangedRender("HandleIsOverheated")]
		public bool isOverheated { get; private set; }

		[Networked]
		[OnChangedRender("HandleIsExploded")]
		public bool isExploded { get; private set; }

		[Networked]
		public int itemSoldValue { get; private set; }

		[OnChangedRender("OnButtonStateChanged")]
		[Networked]
		[Capacity(11)]
		public NetworkArray<bool> isButtonPressed => default;

		[Networked]
		[Capacity(11)]
		private NetworkArray<TickTimer> _timerResetButton => default;

		[Networked]
		private TickTimer _timerAnimationFinished { get; set; }

		[Networked]
		private TickTimer _timerItemSell { get; set; }

		[Networked]
		private TickTimer _timerRecoverExplosion { get; set; }

		[Networked]
		public int randomButtonId { get; private set; }

		[Networked]
		public float heatMeter { get; private set; }

		private Vector3 _capsulePoint0 => transform.position + CAPSULE_POSITION - Vector3.up * (CAPSULE_HEIGHT * 0.5f - CAPSULE_RADIUS);

		private Vector3 _capsulePoint1 => transform.position + CAPSULE_POSITION + Vector3.up * (CAPSULE_HEIGHT * 0.5f - CAPSULE_RADIUS);

		public override void Spawned()
		{
			base.Spawned();
			Setup();
		}

		public override void Despawned(NetworkRunner runner, bool hasState)
		{
			base.Despawned(runner, hasState);
		}

		public virtual void Setup()
		{
			for (int i = 0; i < BUTTON_COUNT; i++)
			{
				_buttonViewsGroup0[i].Setup(this, 0, i);
			}
			if (HasStateAuthority)
			{
				randomButtonId = UnityEngine.Random.Range(0, BUTTON_COUNT);
				isSellingInProgress = false;
				isOverheated = false;
				isExploded = false;
				itemSoldValue = 0;
				ResetButtonsState();
			}
			else
			{
				OnButtonStateChanged();
				HandleIsExploded();
				_view.SetOverheatedColor(isOverheated);
			}
		}

		private void ResetButtonsState()
		{
			if (!HasStateAuthority)
			{
				return;
			}
			for (int i = 0; i < BUTTON_COUNT; i++)
			{
				isButtonPressed.Set(i, false);
				_timerResetButton.Set(i, TickTimer.None);
			}
		}

		private void OnButtonStateChanged()
		{
			for (int i = 0; i < BUTTON_COUNT; i++)
			{
				_buttonViewsGroup0[i].SetBackButtonEmission(isButtonPressed[i], i == randomButtonId);
			}
		}

		public override void FixedUpdateNetwork()
		{
			base.FixedUpdateNetwork();
			if (!HasStateAuthority)
			{
				return;
			}
			if (_timerItemSell.Expired(Runner))
			{
				_timerItemSell = TickTimer.None;
				DespawnItemsKillPlayersAndStoreValues();
			}
			if (_timerAnimationFinished.Expired(Runner))
			{
				OnItemSellingAnimationFinished();
				_timerAnimationFinished = TickTimer.None;
			}
			if (_timerRecoverExplosion.Expired(Runner))
			{
				RPC_RecoverExplosion();
				_timerRecoverExplosion = TickTimer.None;
			}
			if (!isSellingInProgress && !isExploded)
			{
				for (int i = 0; i < BUTTON_COUNT; i++)
				{
					if (isButtonPressed[i] && _timerResetButton[i].Expired(Runner))
					{
						isButtonPressed.Set(i, false);
						_timerResetButton.Set(i, TickTimer.None);
					}
				}
			}
			if (heatMeter > 0f)
			{
				isOverheated = heatMeter > (isOverheated ? HEAT_TO_EXPLOSION * 0.5f : HEAT_TO_EXPLOSION - HEAT_PER_ANIMATION);
				heatMeter -= HEAT_REDUCTION_PER_SECOND * Runner.DeltaTime;
			}
		}

		[Rpc(RpcSources.All, RpcTargets.All)]
		private void RPC_StartItemSelling(float randomWaitTime)
		{
			if (HasStateAuthority)
			{
				isSellingInProgress = true;
				for (int i = 0; i < BUTTON_COUNT; i++)
				{
					_timerResetButton.Set(i, TickTimer.None);
				}
			}
			_view.StopValueTextAnimation();
			_view.PlayItemSellAnimation(ANIMATION_DURATION_CLOSE_DOOR, ANIMATION_DURATION_LIGHT_EFFECT, ANIMATION_DURATION_OPEN_DOOR, randomWaitTime);
		}

		private int SellItem(GrabbableItem grabbableItem)
		{
			int value = 0;
			if (!grabbableItem.itemData.type.HasFlag(ItemData.Type.Unidentified) && !_itemsInMachine.Contains(grabbableItem))
			{
				int containedValue = 0;
				if (grabbableItem.CompareTag("Backpack") && grabbableItem.TryGetComponent(out InventoryBag bag))
				{
					List<GrabbableItem> containedItems = bag.GetContainedItems();
					bag.EmptyContents();
					foreach (GrabbableItem containedItem in containedItems)
					{
						if (grabbableItem.isVisible)
						{
							containedValue += SellItem(containedItem);
						}
					}
				}
				_itemsInMachine.Add(grabbableItem);
				ItemData itemData = grabbableItem.itemData;
				value = itemData.value + containedValue;
				Analytics.Track("ItemSell", ("ItemName", itemData.name), ("ItemType", itemData.type.ToString()), ("ItemValue", itemData.value));
			}
			grabbableItem.RPC_HandleItemSold();
			return value;
		}

		private void DespawnItemsKillPlayersAndStoreValues()
		{
			Collider[] playerColliders = Physics.OverlapCapsule(_capsulePoint0, _capsulePoint1, CAPSULE_RADIUS, LayerManager.playerLayer);
			foreach (Collider playerCollider in playerColliders)
			{
				if (TriggerUtilities.TryGetNetPlayerFromCollider(playerCollider, out NetPlayer netPlayer))
				{
					netPlayer.Hit(1000, transform.position, null, null, Vector3.zero, HIT_NAME_SELLING, Id);
				}
			}
			Collider[] itemColliders = Physics.OverlapCapsule(_capsulePoint0, _capsulePoint1, CAPSULE_RADIUS, LayerManager.itemHeldLayer | LayerManager.itemLayer);
			_itemsInMachine.Clear();
			foreach (Collider itemCollider in itemColliders)
			{
				if (TriggerUtilities.TryGetItemFromCollider(itemCollider, out GrabbableItem grabbableItem) && grabbableItem.isVisible)
				{
					itemSoldValue += SellItem(grabbableItem);
				}
			}
		}

		private void OnItemSellingAnimationFinished()
		{
			if (!HasStateAuthority)
			{
				return;
			}
			isSellingInProgress = false;
			ResetButtonsState();
			randomButtonId = UnityEngine.Random.Range(0, BUTTON_COUNT);
			if (itemSoldValue > 0)
			{
				RPC_AddPlayerMoneyToAll(itemSoldValue);
				itemSoldValue = 0;
			}
		}

		private void HandleIsOverheated()
		{
			_view.SetOverheatedColor(isOverheated);
			if (isOverheated)
			{
				SFXManager.PlaySFX(_SFXoverheat, _explosionRoot.position, 1f);
			}
		}

		private void HandleIsExploded()
		{
			_view.SetExplodedColor(isExploded);
		}

		[Rpc(RpcSources.All, RpcTargets.All)]
		private void RPC_ExplodeMachine()
		{
			if (HasStateAuthority)
			{
				heatMeter = 0f;
				isOverheated = false;
				isExploded = true;
				ResetButtonsState();
			}
			Runner.Spawn(_explosionPrefab, _explosionRoot.position, Quaternion.identity);
			SFXManager.PlaySFX(_SFXexplosion, _explosionRoot.position, 1f);
		}

		[Rpc(RpcSources.All, RpcTargets.All)]
		private void RPC_RecoverExplosion()
		{
			if (HasStateAuthority)
			{
				heatMeter = 0f;
				isOverheated = false;
				isExploded = false;
				randomButtonId = UnityEngine.Random.Range(0, BUTTON_COUNT);
			}
		}

		[Rpc(RpcSources.All, RpcTargets.All)]
		private void RPC_AddPlayerMoneyToAll(int amount)
		{
			if (amount >= 0)
			{
				_view.PlayValueTextAnimation(amount);
				GameManager.AddPlayerMoney(amount);
			}
		}

		[Rpc(RpcSources.All, RpcTargets.All)]
		public void RPC_ButtonPressed(int buttonId)
		{
			_buttonViewsGroup0[buttonId].PlayButtonPressedAnimation();
			if (isExploded)
			{
				return;
			}
			SFXManager.PlaySFX(_keyPressSFXs[buttonId], transform.position, 1f);
			if (!HasStateAuthority)
			{
				return;
			}
			isButtonPressed.Set(buttonId, true);
			_timerResetButton.Set(buttonId, TickTimer.CreateFromSeconds(Runner, BUTTON_RESET_TIME));
			heatMeter += HEAT_PER_BUTTON_PRESS;
			if (isSellingInProgress || randomButtonId != buttonId)
			{
				return;
			}
			heatMeter += HEAT_PER_ANIMATION;
			if (heatMeter < HEAT_TO_EXPLOSION)
			{
				float randomWaitTime = UnityEngine.Random.Range(ANIMATION_DELAY_MIN, ANIMATION_DELAY_MAX);
				RPC_StartItemSelling(randomWaitTime);
				_timerItemSell = TickTimer.CreateFromSeconds(Runner, ANIMATION_DURATION_TO_SELL_ITEM);
				_timerAnimationFinished = TickTimer.CreateFromSeconds(Runner, randomWaitTime + ANIMATION_TOTAL_DURATION);
			}
			else
			{
				RPC_ExplodeMachine();
				_timerRecoverExplosion = TickTimer.CreateFromSeconds(Runner, TIME_TO_RECOVER_AFTER_EXPLOSION);
			}
		}

		private void OnDrawGizmos()
		{
			Gizmos.color = Color.green;
			Gizmos.DrawWireSphere(_capsulePoint0, CAPSULE_RADIUS);
			Gizmos.DrawWireSphere(_capsulePoint1, CAPSULE_RADIUS);
			Gizmos.DrawLine(_capsulePoint0, _capsulePoint1);
		}

	}
}
