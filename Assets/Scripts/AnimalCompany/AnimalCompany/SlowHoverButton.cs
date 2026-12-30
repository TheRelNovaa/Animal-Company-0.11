using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR;
using System;
using UnityEngine;

namespace AnimalCompany
{
	public class SlowHoverButton : MonoBehaviour
	{
		public Action OnActivate;

		public float holdTime = 2f;

		public RandomSFX activateSound;

		[Header("Look")]
		[Tooltip("Over the course of a hold this object will be scaled from the base to (1,1,1)")]
		public Transform scaler;

		public MeshRenderer scalerRenderer;

		public Vector3 baseScale = Vector3.zero;

		private Collider _collider;

		private HandSide _handSide;

		private float _timer;

		private bool _pressed;

		public void SetHoldTime(float time)
		{
			holdTime = time;
		}

		private void OnValidate()
		{
			gameObject.layer = LayerManager.LAYER_LOCALPLAYERONLYTRIGGER;
			foreach (Collider collider in GetComponentsInChildren<Collider>())
			{
				collider.isTrigger = true;
			}
		}

		private void OnEnable()
		{
			_pressed = false;
			_timer = 0f;
			SetHoverEffect(0f);
		}

		private void OnDisable()
		{
			_collider = null;
			_pressed = false;
			_timer = 0f;
			SetHoverEffect(0f);
		}

		private void Update()
		{
			if (_collider == null || _pressed)
			{
				return;
			}
			_timer += Time.deltaTime;
			SetHoverEffect(_timer / holdTime);
			XRInputManager.SendHapticImpulse(_handSide, _timer / holdTime * 0.5f, Time.deltaTime);
			if (_timer >= holdTime)
			{
				XRInputManager.SendHapticImpulse(_handSide, 1f, 0.1f);
				activateSound.Play(transform.position, 1f, SFXPlayMode.LocalOnly);
				OnActivate?.Invoke();
				_pressed = true;
			}
		}

		private void SetHoverEffect(float t)
		{
			scalerRenderer.enabled = t > 0.01f;
			scaler.localScale = Vector3.Lerp(baseScale, Vector3.one, 1f - Mathf.Pow(1f - t, 3f));
		}

		private void OnTriggerEnter(Collider other)
		{
			if (other.gameObject.tag != "Hands")
			{
				return;
			}
			_handSide = HandSide.Left;
			XRController controller = other.gameObject.GetComponentInParent<XRController>();
			bool isLeft = controller != null ? controller.controllerNode == XRNode.LeftHand : other.gameObject.name.EndsWith("_L");
			_handSide = isLeft ? HandSide.Left : HandSide.Right;
			XRInputManager.SendHapticImpulse(_handSide, 0.7f, 0.1f);
			_collider = other;
		}

		private void OnTriggerExit(Collider other)
		{
			if (other == _collider)
			{
				_collider = null;
				_pressed = false;
				_timer = 0f;
				scaler.localScale = baseScale;
				SetHoverEffect(0f);
			}
		}
	}
}
