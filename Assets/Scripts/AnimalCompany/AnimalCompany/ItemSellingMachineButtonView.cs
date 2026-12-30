using UnityEngine;

namespace AnimalCompany
{
	public class ItemSellingMachineButtonView : MonoBehaviour
	{
		private static readonly int PROP_BUTTON_EMISSION_COLOR = Shader.PropertyToID("_EmissionColor");

		private static readonly Color BUTTON_PRESSED_COLOR_CORRECT = new Color(0f, 1.3f, 0.78f, 1f);

		private static readonly Color BUTTON_PRESSED_COLOR_INCORRECT = new Color(1.3f, 0f, 0.1f, 1f);

		private const float PRESS_DEBOUNCE_TIME = 0.2f;

		private const float BUTTON_LOCAL_Z_PRESSED = -0.082f;

		public ItemSellingMachineController controller;

		public int buttonGroupId;

		public int buttonId;

		[SerializeField]
		private Transform _buttonTransform;

		[SerializeField]
		private MeshRenderer _buttonRenderer;

		[SerializeField]
		private MeshRenderer _buttonBackRenderer;

		private float _lastKeyPressTime;

		private int _tweenID;

		private void OnDestroy()
		{
			LeanTween.cancel(_tweenID);
		}

		public void Setup(ItemSellingMachineController controller, int buttonGroupId, int buttonId)
		{
			this.controller = controller;
			this.buttonGroupId = buttonGroupId;
			this.buttonId = buttonId;
		}

		private void OnTriggerEnter(Collider other)
		{
			if (Time.time - _lastKeyPressTime < PRESS_DEBOUNCE_TIME)
			{
				return;
			}
			if (other.attachedRigidbody == null || !other.gameObject.CompareTag("Hands"))
			{
				return;
			}
			if (other.attachedRigidbody.gameObject.GetComponentInParent<GorillaLocomotion.Player>() == null)
			{
				return;
			}
			_lastKeyPressTime = Time.time;
			controller.RPC_ButtonPressed(buttonId);
		}

		public void PlayButtonPressedAnimation()
		{
			LeanTween.cancel(_tweenID);
			_buttonRenderer.material.SetColor(PROP_BUTTON_EMISSION_COLOR, BUTTON_PRESSED_COLOR_CORRECT);
			_tweenID = LeanTween.value(0f, 1f, 0.2f)
				.setEaseOutCirc()
				.setOnUpdate((float val) =>
				{
					if (_buttonTransform == null)
					{
						LeanTween.cancel(_tweenID);
						return;
					}
					_buttonTransform.localPosition = new Vector3(0f, 0f, Mathf.Lerp(0f, BUTTON_LOCAL_Z_PRESSED, val));
				})
				.setOnComplete(() =>
				{
					_tweenID = LeanTween.value(0f, 1f, 0.07f)
						.setEaseOutCirc()
						.setOnUpdate((float val) =>
						{
							if (_buttonTransform == null)
							{
								LeanTween.cancel(_tweenID);
								return;
							}
							_buttonTransform.localPosition = new Vector3(0f, 0f, Mathf.Lerp(BUTTON_LOCAL_Z_PRESSED, 0f, val));
						})
						.setOnComplete(() =>
						{
							_buttonRenderer.material.SetColor(PROP_BUTTON_EMISSION_COLOR, Color.black);
							_buttonTransform.localPosition = Vector3.zero;
						})
						.id;
				})
				.id;
		}

		public void SetBackButtonEmission(bool isOn, bool isCorrect)
		{
			_buttonBackRenderer.material.SetColor(PROP_BUTTON_EMISSION_COLOR, isOn ? (isCorrect ? BUTTON_PRESSED_COLOR_CORRECT : BUTTON_PRESSED_COLOR_INCORRECT) : Color.black);
		}
	}
}
