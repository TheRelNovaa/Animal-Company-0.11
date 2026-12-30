using Fusion;
using System.Linq;
using System;
using System.Collections.Generic;
using SpatialSys.ObservableState;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AnimalCompany
{
	public class ItemVendingMachine : MonoBehaviour
	{
		[SerializeField]
		private List<ItemData> _items;

		[SerializeField]
		private List<ItemData> _devItems;

		[SerializeField]
		private TextMeshProUGUI _priceText;

		[SerializeField]
		private Image _currencyIcon;

		[SerializeField]
		private Transform _previewRoot;

		[SerializeField]
		private RandomSFX _successSFX;

		[SerializeField]
		private RandomSFX _errorSFX;

		private TerminalKeyInputListener _keyInputListener;

		private Dictionary<ItemData, GameObject> _previews = new Dictionary<ItemData, GameObject>();

		private int _currItemIndex;

		private int _tweenID;

		private bool _addedDevItems;

		private static int _updateLimitFrame;

		private static int _numItemsBoughtRecently;

		private static float? _lastItemLimitCheckTime;

		private const float PREVIEW_ROTATE_SPEED = 25f;

		private const int ITEM_BUY_COUNT_LIMIT = 10;

		private const int ITEM_BUY_TIME_LIMIT = 60;

		private static bool IsPurchaseLimited => _lastItemLimitCheckTime.HasValue && _numItemsBoughtRecently >= ITEM_BUY_COUNT_LIMIT;

		private void Awake()
		{
			_keyInputListener = GetComponent<TerminalKeyInputListener>();
			_keyInputListener.onKeyInput += HandleKeyInput;
			App.RegisterObserver(HandleUserIsDeveloperChanged, App.state.user.isDeveloper);
		}

		private void OnDestroy()
		{
			App.DeregisterObserver(HandleUserIsDeveloperChanged);
		}

		private void HandleUserIsDeveloperChanged(StateChangedEventArgs args)
		{
			if (App.state.user.isDeveloper)
			{
				if (!_addedDevItems)
				{
					_addedDevItems = true;
					_items.AddRange(_devItems);
				}
			}
			else if (_addedDevItems)
			{
				_items.RemoveAll(item => _devItems.Contains(item));
			}
		}

		private void Start()
		{
			UpdateCurrentPreview();
		}

		private void Update()
		{
			_previewRoot.Rotate(Vector3.up * PREVIEW_ROTATE_SPEED * Time.deltaTime);
			UpdateItemLimitCheck();
			if (IsPurchaseLimited)
			{
				int secondsLeft = ITEM_BUY_TIME_LIMIT - (int)(Time.time - _lastItemLimitCheckTime.Value);
				_priceText.text = "00:" + secondsLeft.ToString("D2");
				_currencyIcon.enabled = false;
			}
		}

		private void UpdateItemLimitCheck()
		{
			if (Time.frameCount - _updateLimitFrame > 0 && _lastItemLimitCheckTime.HasValue)
			{
				if (Time.time - _lastItemLimitCheckTime.Value > ITEM_BUY_TIME_LIMIT)
				{
					_lastItemLimitCheckTime = null;
					_numItemsBoughtRecently = 0;
					UpdateCurrentPreview();
				}
				_updateLimitFrame = Time.frameCount;
			}
		}

		private void HandleKeyInput(KeyCode keyCode, TerminalKeyType keyType)
		{
			if (keyCode == KeyCode.Return)
			{
				TryToBuy();
			}
			else if (keyCode == KeyCode.RightArrow)
			{
				SwitchCurrentItem(1);
			}
			else if (keyCode == KeyCode.LeftArrow)
			{
				SwitchCurrentItem(-1);
			}
		}

		private void SwitchCurrentItem(int incr)
		{
			_currItemIndex = (_currItemIndex + incr + _items.Count) % _items.Count;
			UpdateCurrentPreview();
		}

		private void TryToBuy()
		{
			if (NetworkManager.instance?.currentRunner == null && NetworkManager.instance.currentRunner.IsRunning)
			{
				return;
			}
			UpdateItemLimitCheck();
			if (IsPurchaseLimited)
			{
				return;
			}
			ItemData item = _items[_currItemIndex];
			if (!GameManager.TrySpendMoney(item.price))
			{
				AnimateNotEnoughMoney();
				SFXManager.PlaySFXAsRPC(_errorSFX, transform.position, 1f);
				return;
			}
			if (item.prefab)
			{
				NetworkObject spawned = NetworkManager.instance.currentRunner.Spawn(item.prefab, _previewRoot.position, _previewRoot.rotation);
				bool attached = false;
				try
				{
					NetPlayer localPlayer = NetPlayer.localPlayer;
					GrabbableItem grabbable = spawned.GetComponent<GrabbableItem>();
					if (localPlayer != null && grabbable != null)
					{
						foreach (AttachedItemAnchor anchor in localPlayer.anchors)
						{
							if (grabbable.allowAttachToBack)
							{
								if (anchor.location != AttachedLocation.Back)
								{
									continue;
								}
							}
							else
							{
								if (anchor.location == AttachedLocation.Back)
								{
									continue;
								}
								if (anchor.isHand)
								{
									HandController hand = anchor.location == AttachedLocation.LeftHand ? PlayerController.instance?.leftHandController : PlayerController.instance?.rightHandController;
									if (hand != null && !hand.hasBeenTracked)
									{
										continue;
									}
								}
							}
							if (!anchor.grabbedItem.IsValid)
							{
								attached = true;
								anchor.RPC_TryGrabItem(grabbable.Id);
							}
						}
					}
				}
				catch (Exception e)
				{
					Log.Error("Error attaching item on buy", e);
				}
				if (!attached && spawned.TryGetComponent(out Rigidbody rigidbody))
				{
					rigidbody.AddForce(transform.forward * 3f, ForceMode.VelocityChange);
				}
				_numItemsBoughtRecently++;
				if (!_lastItemLimitCheckTime.HasValue)
				{
					_lastItemLimitCheckTime = Time.time;
				}
			}
			else
			{
				GameManager.AddPlayerMoney(item.value);
			}
			SFXManager.PlaySFXAsRPC(_successSFX, transform.position, 1f);
			Analytics.Track("ItemBuy", ("ItemName", item.name), ("ItemType", item.type.ToString()), ("ItemPrice", item.price));
		}

		private void UpdateCurrentPreview()
		{
			_priceText.text = $"{_items[_currItemIndex].price}";
			_currencyIcon.enabled = true;
			for (int i = 0; i < _items.Count; i++)
			{
				GetPreviewGameObject(_items[i]).SetActive(i == _currItemIndex);
			}
		}

		private GameObject GetPreviewGameObject(ItemData itemData)
		{
			if (!_previews.ContainsKey(itemData))
			{
				GameObject preview = Instantiate(itemData.preview, _previewRoot);
				preview.SetActive(false);
				_previews.Add(itemData, preview);
			}
			return _previews[itemData];
		}

		private void AnimateNotEnoughMoney()
		{
			LeanTween.cancel(_tweenID);
			_tweenID = LeanTween.value(0f, 1f, 0.3f).setLoopPingPong(1).setOnUpdate((float val) =>
			{
				_priceText.color = Color.green * (1f - val) + Color.red * val;
			}).setOnComplete(() =>
			{
				_priceText.color = Color.green;
			}).id;
		}

		private void OnDrawGizmos()
		{
			Gizmos.color = Color.green;
			Gizmos.DrawWireCube(_previewRoot.position, Vector3.one * 0.2f);
		}

		[ContextMenu("Test Buy")]
		private void TestBuy()
		{
			TryToBuy();
		}

		[ContextMenu("Test Next")]
		private void TestNext()
		{
			SwitchCurrentItem(1);
		}

		[ContextMenu("Test Prev")]
		private void TestPrev()
		{
			SwitchCurrentItem(-1);
		}
	}
}
