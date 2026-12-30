using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR;
using AnimalCompany.API;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AnimalCompany
{
	public class CategoryController : MonoBehaviour
	{
		public DoodEditorManager doodEditor;

		public ApiAvatarItemType category;

		public CanvasGroup canvasGroup;

		public MeshRenderer filledRenderer;

		public MeshRenderer wireRenderer;

		public Transform animScaler;

		public TextMeshProUGUI categoryText;

		public Image uiIcon;

		public Color selectedUIColor;

		public Color unselectedUIColor;

		public RandomSFX interactSFX;

		public string categoryEmptyPlaceholderText;

		private float _alpha;

		private int _selectTweenID;

		[HideInInspector]
		public Vector3 lastLocalPosition;

		private void Awake()
		{
			categoryText.text = category == ApiAvatarItemType.None ? "Color" : category.GetPrettyName();
		}

		public void SetAlpha(float f)
		{
			filledRenderer.material.SetFloat("_Alpha", f);
			wireRenderer.material.SetFloat("_Alpha", f);
			canvasGroup.alpha = 1f - Mathf.Pow(1f - f, 5f);
			bool visible = f > 0.01f;
			filledRenderer.enabled = visible;
			wireRenderer.enabled = visible;
			canvasGroup.gameObject.SetActive(visible);
			_alpha = f;
		}

		public void SetIsSelectedVisual(bool selected)
		{
			filledRenderer.gameObject.SetActive(selected);
			wireRenderer.gameObject.SetActive(!selected);
			categoryText.color = selected ? selectedUIColor : unselectedUIColor;
			uiIcon.color = selected ? selectedUIColor : unselectedUIColor;
		}

		[ContextMenu("SELECT ME")]
		private void TestSelect()
		{
			doodEditor.SelectCategory(this);
		}

		private void OnTriggerEnter(Collider other)
		{
			if (_alpha <= 0.1f || other.gameObject.tag != "Hands")
			{
				return;
			}
			XRController controller = other.gameObject.GetComponentInParent<XRController>();
			bool isLeft = controller != null ? controller.controllerNode == XRNode.LeftHand : other.gameObject.name.EndsWith("_L");
			doodEditor.SelectCategory(this);
			XRInputManager.SendHapticImpulse(isLeft ? HandSide.Left : HandSide.Right, 0.4f, 0.1f);
			interactSFX.Play(transform.position, 1f, SFXPlayMode.LocalOnly);
			LeanTween.cancel(_selectTweenID);
			_selectTweenID = LeanTween.value(animScaler.gameObject, 1.5f, 1f, 0.32f)
				.setEaseOutCubic()
				.setOnUpdate((float val) => animScaler.localScale = new Vector3(val, val, val))
				.id;
		}
	}
}
