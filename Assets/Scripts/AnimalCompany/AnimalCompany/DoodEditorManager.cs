using System;
using System.Collections.Generic;
using AnimalCompany.API;
using SpatialSys.ObservableState;
using TMPro;
using UnityEngine;

namespace AnimalCompany
{
	public class DoodEditorManager : MonoBehaviour
	{
		public GameObject categoryWithItemsParent;

		public GameObject categoryColorEditorParent;

		public CategoryScroller categoryScroller;

		public ItemScroller itemScroller;

		public AnimalLabCartManager cart;

		public CollisionTrigger trigger;

		public Transform uiParent;

		private int _uiParentTween;

		public CanvasGroup placeholderParent;

		private int _placeholderParentTween;

		public TextMeshProUGUI emptyCategoryText;

		public AudioSource openSound;

		public AudioSource closeSound;

		public GameObject[] enableWhenOn = new GameObject[0];

		private bool inTrigger;

		private bool isOn;

		private float triggerTimer;

		private const float TRIGGER_TIME = 0.25f;

		private ApiAvatarItemType currentCategory;

		public List<CategoryController> categoryButtons = new List<CategoryController>();

		public CategoryController defaultFocusCategory;

		public List<ItemController> itemButtons = new List<ItemController>();

		private void Awake()
		{
			currentCategory = ApiAvatarItemType.Animal;
			LoadItemsForCategory();
			itemScroller.ResetScroll();
			trigger.onTriggerEnter += TriggerEnter;
			trigger.onTriggerExit += TriggerExit;
			TurnOff();
		}

		private void OnEnable()
		{
			App.RegisterObserver(OnDraftAvatarChanged, App.state.user.draftAvatar);
		}

		private void OnDisable()
		{
			App.DeregisterObserver(OnDraftAvatarChanged);
		}

		private void OnDraftAvatarChanged(StateChangedEventArgs args)
		{
			foreach (ItemController itemButton in itemButtons)
			{
				if (itemButton.gameObject.activeSelf)
				{
					itemButton.UpdateIsEquipped();
				}
			}
			cart.RecalculateCart();
		}

		private void TriggerEnter(Collider other)
		{
			if (other.CompareTag("MainCamera"))
			{
				inTrigger = true;
			}
		}

		private void TriggerExit(Collider other)
		{
			if (other.CompareTag("MainCamera"))
			{
				inTrigger = false;
			}
		}

		private void Update()
		{
			if (inTrigger)
			{
				if (!isOn)
				{
					triggerTimer += Time.deltaTime;
					if (triggerTimer >= TRIGGER_TIME)
					{
						TurnOn();
					}
				}
			}
			else if (isOn)
			{
				triggerTimer -= Time.deltaTime;
				if (triggerTimer <= 0f)
				{
					TurnOff();
				}
			}
		}

		private void TurnOn()
		{
			isOn = true;
			openSound.Play();
			LeanTween.cancel(_uiParentTween);
			LeanTween.cancel(_placeholderParentTween);
			uiParent.gameObject.SetActive(true);
			_placeholderParentTween = LeanTween.value(0f, 1f, 0.4f).setEaseInCubic().setOnUpdate((Action<float>)PlaceholderTween).id;
			_uiParentTween = LeanTween.value(0f, 1f, 0.75f).setEaseInOutCirc().setOnUpdate((Action<float>)UITween).id;
			foreach (GameObject go in enableWhenOn)
			{
				go.SetActive(true);
			}
			categoryScroller.FocusOnCategory(defaultFocusCategory);
			SelectCategory(defaultFocusCategory);
		}

		private void TurnOff(bool playSound = true)
		{
			isOn = false;
			if (playSound)
			{
				closeSound.Play();
			}
			LeanTween.cancel(_uiParentTween);
			LeanTween.cancel(_placeholderParentTween);
			_placeholderParentTween = LeanTween.value(1f, 0f, 0.75f).setEaseInOutCubic().setOnUpdate((Action<float>)PlaceholderTween).id;
			_uiParentTween = LeanTween.value(1f, 0f, 0.5f).setEaseInCubic().setOnUpdate((Action<float>)UITween).setOnComplete(() => uiParent.gameObject.SetActive(false)).id;
			foreach (GameObject go in enableWhenOn)
			{
				go.SetActive(false);
			}
		}

		private void PlaceholderTween(float f)
		{
			placeholderParent.alpha = 1f - f;
			placeholderParent.transform.localScale = Vector3.Lerp(Vector3.one, Vector3.one * 1.5f, f);
			placeholderParent.transform.localPosition = new Vector3(placeholderParent.transform.localPosition.x, placeholderParent.transform.localPosition.y, Mathf.Lerp(0f, -1.5f, f));
		}

		private void UITween(float f)
		{
			uiParent.transform.localPosition = new Vector3(0f, 0f, Mathf.Lerp(5f, 0f, f));
		}

		public void SelectCategory(CategoryController categoryController)
		{
			currentCategory = categoryController.category;
			foreach (CategoryController categoryButton in categoryButtons)
			{
				categoryButton.SetIsSelectedVisual(categoryButton == categoryController);
			}
			if (categoryController.category == ApiAvatarItemType.None)
			{
				categoryWithItemsParent.SetActive(false);
				categoryColorEditorParent.SetActive(true);
				emptyCategoryText.gameObject.SetActive(false);
				return;
			}
			categoryWithItemsParent.SetActive(true);
			categoryColorEditorParent.SetActive(false);
			if (LoadItemsForCategory() == 0)
			{
				emptyCategoryText.gameObject.SetActive(true);
				emptyCategoryText.text = categoryController.categoryEmptyPlaceholderText;
			}
			else
			{
				emptyCategoryText.gameObject.SetActive(false);
			}
			itemScroller.ResetScroll();
		}

		private int LoadItemsForCategory()
		{
			foreach (ItemController itemButton in itemButtons)
			{
				itemButton.ClearItem();
			}
			List<AvatarItemState> items = GetItemsForCategory(currentCategory);
			int offset = 0;
			if (currentCategory.IsAccesory())
			{
				itemButtons[0].gameObject.SetActive(true);
				itemButtons[0].SetItem(null, currentCategory, true);
				offset = 1;
			}
			for (int i = 0; i < items.Count; i++)
			{
				if (i + offset >= itemButtons.Count)
				{
					Debug.LogWarning("Too many items for category: " + currentCategory);
					break;
				}
				itemButtons[i + offset].gameObject.SetActive(true);
				itemButtons[i + offset].SetItem(items[i], currentCategory);
			}
			return items.Count + offset;
		}

		private List<AvatarItemState> GetItemsForCategory(ApiAvatarItemType category)
		{
			List<AvatarItemState> items = new List<AvatarItemState>();
			foreach (AvatarItemState item in App.state.avatarItems.all.Values)
			{
				if (item.type.value == category && (item.showInShop.value || AvatarItemUtil.IsItemOwned(item.id)))
				{
					items.Add(item);
				}
			}
			return items;
		}
	}
}
