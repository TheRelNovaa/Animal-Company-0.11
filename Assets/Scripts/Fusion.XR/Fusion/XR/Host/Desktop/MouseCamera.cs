using Fusion.XR.Host.Rig;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fusion.XR.Host.Desktop
{
	public class MouseCamera : MonoBehaviour
	{
		public InputActionProperty mouseXAction;

		public InputActionProperty mouseYAction;

		public bool forceRotation;

		public HardwareRig rig;

		[Header("Mouse point of view")]
		public Vector2 maxMouseInput = new Vector2(10f, 10f);

		public float maxHeadRotationSpeed = 30f;

		public Vector2 sensitivity = new Vector2(10f, 10f);

		public float maxHeadAngle = 65f;

		public float minHeadAngle = 65f;

		private Vector3 rotation = Vector3.zero;

		private Vector2 mouseInput;

		private Transform Head => rig == null ? null : rig.headset.transform;

		private void Awake()
		{
			if (mouseXAction.action.bindings.Count == 0)
			{
				mouseXAction.action.AddBinding("<Mouse>/delta/x");
			}
			if (mouseYAction.action.bindings.Count == 0)
			{
				mouseYAction.action.AddBinding("<Mouse>/delta/y");
			}
			mouseXAction.action.Enable();
			mouseYAction.action.Enable();
			if (rig == null)
			{
				rig = GetComponentInParent<HardwareRig>();
			}
		}

		private void Update()
		{
			if (!forceRotation && !Mouse.current.rightButton.isPressed)
			{
				return;
			}
			mouseInput.x = mouseXAction.action.ReadValue<float>() * Time.deltaTime * sensitivity.x;
			mouseInput.y = mouseYAction.action.ReadValue<float>() * Time.deltaTime * sensitivity.y;
			mouseInput.y = Mathf.Clamp(mouseInput.y, -maxMouseInput.y, maxMouseInput.y);
			mouseInput.x = Mathf.Clamp(mouseInput.x, -maxMouseInput.x, maxMouseInput.x);
			rotation.x = Head.eulerAngles.x - mouseInput.y;
			rotation.y = Head.eulerAngles.y + mouseInput.x;
			if (rotation.x > maxHeadAngle && rotation.x < 360f - minHeadAngle)
			{
				// outside of the allowed range: go back to the closest limit
				if (Mathf.Abs(maxHeadAngle - rotation.x) < Mathf.Abs(rotation.x - (360f - minHeadAngle)))
				{
					rotation.x = maxHeadAngle;
				}
				else
				{
					rotation.x = -minHeadAngle;
				}
			}
			else if (rotation.x < -minHeadAngle)
			{
				rotation.x = -minHeadAngle;
			}
			Head.rotation = Quaternion.Lerp(Head.rotation, Quaternion.Euler(rotation), maxHeadRotationSpeed * Time.deltaTime);
		}
	}
}
