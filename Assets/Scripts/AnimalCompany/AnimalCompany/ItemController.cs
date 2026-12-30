using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR;
using SpatialSys.ObservableState;
using AnimalCompany.API;
using AnimalCompany.AvatarSystem;
using TMPro;
using UnityEngine;

namespace AnimalCompany
{
	public class ItemController : MonoBehaviour
	{
		public DoodEditorManager editorManager;

		public CollisionTrigger trigger;

		public AvatarSystemCatalog avatarSystemCatalog;

		public GameObject defaultViewPrefab;

		public GameObject clearItemViewPrefab;

		public GameObject equippedElement;

		public Transform viewRoot;

		public TextMeshProUGUI itemNameText;

		public GameObject priceTagRoot;

		public TextMeshProUGUI priceTagText;

		public float viewBoundsSize;

		public RandomSFX interactSFX;

		private AvatarItemState _itemData;

		private bool _isNullAccessory;

		private ApiAvatarItemType _itemType;

		private void Awake()
		{
			trigger.onTriggerEnter += TriggerEnter;
		}

		public void ClearItem()
		{
			DestroyViews();
			gameObject.SetActive(false);
		}

		public void SetItem(AvatarItemState data, ApiAvatarItemType itemType, bool isNullAccesory = false)
		{
			_itemData = data;
			_itemType = itemType;
			if (isNullAccesory)
			{
				_isNullAccessory = true;
				GameObject clearView = Instantiate(clearItemViewPrefab);
				clearView.transform.SetParent(viewRoot, false);
				clearView.transform.localPosition = Vector3.zero;
				clearView.transform.localRotation = Quaternion.identity;
				equippedElement.SetActive(false);
				priceTagRoot.SetActive(false);
				itemNameText.text = "None";
				UpdateIsEquipped();
				return;
			}
			if (data == null)
			{
				Debug.LogWarning("Item data is null");
				return;
			}
			itemNameText.text = data.name;
			_isNullAccessory = false;
			if (!avatarSystemCatalog.shopPrefabsLookup.TryGetValue(data.id, out GameObject prefab))
			{
				prefab = defaultViewPrefab;
			}
			GameObject view = Instantiate(prefab);
			Bounds bounds = new Bounds(view.transform.position, Vector3.zero);
			foreach (Renderer renderer in view.GetComponentsInChildren<Renderer>())
			{
				bounds.Encapsulate(renderer.bounds);
			}
			if (bounds.size != Vector3.zero)
			{
				view.transform.localScale = Vector3.one * viewBoundsSize / bounds.size.magnitude;
			}
			else
			{
				Debug.LogWarning("Item prefab has no bounds. Meaning it probably doesnt have any Renderer's: " + data.name.value);
			}
			bool isOwned = AvatarItemUtil.IsItemOwned(data.id);
			priceTagRoot.SetActive(!isOwned);
			if (!isOwned)
			{
				priceTagText.text = data.hardPrice.value.ToString();
			}
			view.transform.SetParent(viewRoot, false);
			view.transform.localPosition = Vector3.zero;
			view.transform.localRotation = Quaternion.identity;
			UpdateIsEquipped();
		}

		public void UpdateIsEquipped()
		{
			if (_isNullAccessory)
			{
				bool isNoneEquipped = true;
				foreach (StatePrimitive<string> accessory in App.state.user.draftAvatar.accessories)
				{
					if (App.state.avatarItems.all.TryGetValue(accessory.value, out AvatarItemState accessoryItem) && accessoryItem.type == _itemType)
					{
						isNoneEquipped = false;
						break;
					}
				}
				equippedElement.SetActive(isNoneEquipped);
				return;
			}
			if (_itemData == null)
			{
				equippedElement.SetActive(false);
				return;
			}
			if (!ApiAvatarItemTypeUtil.IsEquipable(_itemData.type.value))
			{
				foreach (string subItemID in _itemData.subItemsFlat)
				{
					if (App.state.avatarItems.all.TryGetValue(subItemID, out AvatarItemState subItem) && ApiAvatarItemTypeUtil.IsEquipable(subItem.type.value))
					{
						if (App.state.user.draftAvatar.GetStateFromPartType(subItem.type.value).value != subItem.id)
						{
							equippedElement.SetActive(false);
							return;
						}
					}
				}
				equippedElement.SetActive(true);
				return;
			}
			if (ApiAvatarItemTypeUtil.IsAccesory(_itemData.type.value))
			{
				bool isEquipped = false;
				foreach (StatePrimitive<string> accessory in App.state.user.draftAvatar.accessories)
				{
					if (accessory.value == _itemData.id)
					{
						isEquipped = true;
						break;
					}
				}
				equippedElement.SetActive(isEquipped);
				return;
			}
			StatePrimitive<string> part = App.state.user.draftAvatar.GetStateFromPartType(_itemData.type.value);
			equippedElement.SetActive(part != null && part.value == _itemData.id);
		}

		private void TriggerEnter(Collider other)
		{
			if (other.gameObject.tag != "Hands")
			{
				return;
			}
			XRController controller = other.gameObject.GetComponentInParent<XRController>();
			HandSide handSide;
			if (controller != null)
			{
				handSide = controller.controllerNode == XRNode.LeftHand ? HandSide.Left : HandSide.Right;
			}
			else
			{
				handSide = other.gameObject.name.EndsWith("_L") ? HandSide.Left : HandSide.Right;
			}
			XRInputManager.SendHapticImpulse(handSide, 0.55f, 0.1f);
			interactSFX.Play(transform.position, 1f, SFXPlayMode.LocalOnly);
			if (_isNullAccessory)
			{
				App.ExecuteActionOrDelay(new ClearAccessoryFromDraftAvatarAction(_itemType));
			}
			else
			{
				App.ExecuteActionOrDelay(new EquipItemOnDraftAvatarAction(_itemData));
			}
		}

		private void DestroyViews()
		{
			for (int i = viewRoot.childCount - 1; i >= 0; i--)
			{
				Destroy(viewRoot.GetChild(i).gameObject);
			}
		}

		[ContextMenu("Select Item")]
		private void InspectorSelect()
		{
			if (_isNullAccessory)
			{
				App.ExecuteActionOrDelay(new ClearAccessoryFromDraftAvatarAction(_itemType));
			}
			else if (_itemData != null)
			{
				App.ExecuteActionOrDelay(new EquipItemOnDraftAvatarAction(_itemData));
			}
		}

		private void OnDrawGizmos()
		{
			Gizmos.color = Color.green;
			if (viewRoot != null)
			{
				Gizmos.matrix = viewRoot.localToWorldMatrix;
				Gizmos.DrawWireCube(Vector3.zero, Vector3.one * viewBoundsSize);
			}
		}
	}
}
