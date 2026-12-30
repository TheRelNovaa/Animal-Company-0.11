using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine;

namespace AnimalCompany
{
	public class TerminalKeyInput : MonoBehaviour
	{
		public TerminalKeyType keyType;

		public KeyCode keyCode;

		public string keyData;

		public Transform translateTransform;

		public RandomSFX keyPressSFX;

		public TerminalKeyInputListener keyInputListener;

		private int tweenID;

		private float _lastKeyPressTime;

		private const float PRESS_DEBOUNCE_TIME = 0.25f;

		private void OnDestroy()
		{
			LeanTween.cancel(tweenID);
		}

		private void OnTriggerEnter(Collider other)
		{
			if (other.attachedRigidbody == null || other.gameObject.tag != "Hands")
			{
				return;
			}
			XRController controller = other.gameObject.GetComponentInParent<XRController>();
			bool isLeft = controller != null ? controller.controllerNode == XRNode.LeftHand : other.gameObject.name.EndsWith("_L");
			XRInputManager.SendHapticImpulse(isLeft ? HandSide.Left : HandSide.Right, 0.4f, 0.1f);
			Press();
		}

		public void Press()
		{
			if (Time.time - _lastKeyPressTime < PRESS_DEBOUNCE_TIME)
			{
				return;
			}
			keyPressSFX.Play(transform.position, 1f, SFXPlayMode.LocalAndRemote);
			LeanTween.cancel(tweenID);
			tweenID = LeanTween.value(0f, 1f, 0.3f)
				.setEaseOutCirc()
				.setOnUpdate((float val) =>
				{
					if (translateTransform == null)
					{
						LeanTween.cancel(tweenID);
						return;
					}
					translateTransform.localPosition = new Vector3(0f, Mathf.Lerp(-0.4f, 0f, val), 0f);
				})
				.setOnComplete(() =>
				{
					if (translateTransform != null)
					{
						translateTransform.localPosition = Vector3.zero;
					}
				})
				.id;
			keyInputListener.onKeyInput?.Invoke(keyCode, keyType);
			_lastKeyPressTime = Time.time;
		}
	}
}
