using Fusion.XR.Host.Locomotion;
using Fusion.XR.Host.Rig;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fusion.XR.Host.Desktop
{
	public class DesktopController : MonoBehaviour
	{
		public InputActionProperty forwardAction;

		public InputActionProperty rotationAction;

		private HardwareRig rig;

		private RigLocomotion locomotion;

		public float strafeSpeed = 3f;

		public float forwardSpeed = 3f;

		public float rotationSpeed = 180f;

		private void Awake()
		{
			locomotion = GetComponent<RigLocomotion>();
		}

		private void Start()
		{
			if (forwardAction.action != null)
			{
				if (forwardAction.reference == null && forwardAction.action.bindings.Count == 0)
				{
					forwardAction.action.AddCompositeBinding("2DVector")
						.With("Up", "<Keyboard>/w")
						.With("Down", "<Keyboard>/s")
						.With("Left", "<Keyboard>/a")
						.With("Right", "<Keyboard>/d");
				}
				forwardAction.action.Enable();
			}
			if (rotationAction.action != null)
			{
				if (rotationAction.reference == null && rotationAction.action.bindings.Count == 0)
				{
					rotationAction.action.AddCompositeBinding("Axis")
						.With("Positive", "<Keyboard>/e")
						.With("Negative", "<Keyboard>/q");
				}
				rotationAction.action.Enable();
			}
			rig = GetComponentInParent<HardwareRig>();
		}

		private void Update()
		{
			Vector3 groundPosition = ProjectHeadsetGroundPosition();
			if (rotationAction.action != null)
			{
				rig.Rotate(rotationAction.action.ReadValue<float>() * Time.deltaTime * rotationSpeed);
			}
			if (forwardAction.action == null)
			{
				return;
			}
			Vector2 command = forwardAction.action.ReadValue<Vector2>();
			if (Mouse.current.rightButton.isPressed && Mouse.current.leftButton.isPressed)
			{
				command.y = 1f;
			}
			if (command.magnitude == 0f)
			{
				return;
			}
			Vector3 move = command.y * forwardSpeed * Time.deltaTime * rig.headset.transform.forward
				+ command.x * strafeSpeed * Time.deltaTime * rig.headset.transform.right;
			move.y = groundPosition.y - rig.transform.position.y;
			Move(rig.transform.position + move);
		}

		public virtual void Move(Vector3 newPosition)
		{
			rig.Teleport(newPosition);
		}

		private Vector3 ProjectHeadsetGroundPosition()
		{
			Vector3 position = rig.transform.position;
			if (Physics.Raycast(rig.headset.transform.position, -transform.up, out RaycastHit hit) && locomotion.ValidLocomotionSurface(hit.collider))
			{
				position = hit.point;
			}
			return position;
		}
	}
}
