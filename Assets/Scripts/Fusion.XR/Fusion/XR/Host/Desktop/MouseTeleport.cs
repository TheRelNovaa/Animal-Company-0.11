using UnityEngine.InputSystem;
using Fusion.XR.Host.Grabbing;
using Fusion.XR.Host.Locomotion;
using Fusion.XR.Host.Rig;
using UnityEngine;

namespace Fusion.XR.Host.Desktop
{
	public class MouseTeleport : MonoBehaviour
	{
		public HardwareRig rig;

		public Camera mouseCamera;

		public Vector3 defaultLeftHandPosition;

		public Vector3 defaultRightHandPosition;

		public Quaternion defaultLeftHandRotation;

		public Quaternion defaultRightHandRotation;

		public bool forceFirstPersonView;

		public DesktopController hardwareRigControl;

		public HardwareHand grabberHand;

		public HardwareHand beamerHand;

		public RayBeamer rayBeamer;

		private GameObject grabbed;

		public IMouseTeleportHover hoverListener;

		public const float HAND_RANGE = 0.7f;

		private float grabHandDistance;

		private Transform Head => rig == null ? null : rig.headset.transform;

		private void Awake()
		{
			hardwareRigControl = GetComponentInParent<DesktopController>();
			if (mouseCamera == null)
			{
				mouseCamera = GetComponentInChildren<Camera>();
			}
			if (rig == null)
			{
				rig = GetComponentInParent<HardwareRig>();
			}
			defaultLeftHandPosition = Head.InverseTransformPoint(rig.leftHand.transform.position);
			defaultRightHandPosition = Head.InverseTransformPoint(rig.rightHand.transform.position);
			defaultLeftHandRotation = Quaternion.Inverse(Head.rotation) * rig.leftHand.transform.rotation;
			defaultRightHandRotation = Quaternion.Inverse(Head.rotation) * rig.rightHand.transform.rotation;
		}

		private void Start()
		{
			if (forceFirstPersonView)
			{
				mouseCamera.transform.position = Head.position;
				mouseCamera.transform.rotation = Head.rotation;
			}
			grabberHand = rig.leftHand;
			beamerHand = rig.leftHand;
			rayBeamer = beamerHand.GetComponentInChildren<RayBeamer>();
		}

		private bool CheckGrab(Ray mouseRay)
		{
			if (Mouse.current.rightButton.isPressed || !Mouse.current.leftButton.isPressed)
			{
				return false;
			}
			if (!Physics.Raycast(mouseRay, out RaycastHit hit, 40f) || grabbed != null)
			{
				return false;
			}
			Grabbable grabbable = hit.collider.GetComponentInParent<Grabbable>();
			if (!grabbable)
			{
				return false;
			}
			grabbed = grabbable.gameObject;
			rayBeamer.CancelHit();
			grabberHand.transform.position = hit.point;
			grabberHand.isGrabbing = true;
			grabHandDistance = Vector3.Distance(hit.point, mouseRay.origin);
			return true;
		}

		private void CheckUngrab()
		{
			if (!Mouse.current.leftButton.wasReleasedThisFrame && !Mouse.current.leftButton.isPressed && grabbed != null)
			{
				grabbed = null;
				grabberHand.isGrabbing = false;
			}
		}

		private Vector3 SearchTarget(Ray mouseRay)
		{
			if (rayBeamer.BeamCast(out RaycastHit hit, mouseRay.origin, mouseRay.direction))
			{
				hoverListener?.OnHoverHit(hit);
				return hit.point;
			}
			hoverListener?.OnNoHover();
			return mouseRay.origin + mouseRay.direction * 20f;
		}

		private void Update()
		{
			rayBeamer.isRayEnabled = false;
			Ray mouseRay = mouseCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
			if (grabbed == null)
			{
				grabHandDistance = 0f;
			}
			bool justGrabbed = CheckGrab(mouseRay);
			CheckUngrab();
			bool isHovering = hoverListener != null;
			Vector3 target = isHovering ? SearchTarget(mouseRay) : Vector3.zero;
			bool pointHandAtMouse = true;
			if (!justGrabbed && grabbed == null && !Mouse.current.rightButton.isPressed
				&& (Mouse.current.leftButton.isPressed || Mouse.current.leftButton.wasReleasedThisFrame))
			{
				rayBeamer.isRayEnabled = true;
				if (!isHovering)
				{
					target = SearchTarget(mouseRay);
				}
				Quaternion beamRotationInHand = Quaternion.Inverse(beamerHand.transform.rotation) * rayBeamer.origin.rotation;
				beamerHand.transform.rotation = Quaternion.LookRotation(target - rayBeamer.origin.position) * Quaternion.Inverse(beamRotationInHand);
				pointHandAtMouse = false;
			}
			rig.rightHand.transform.position = Head.TransformPoint(defaultRightHandPosition);
			rig.rightHand.transform.rotation = Head.rotation * defaultLeftHandRotation;
			if (grabHandDistance != 0f)
			{
				rig.leftHand.transform.position = mouseRay.origin + mouseRay.direction * grabHandDistance;
			}
			else if (!justGrabbed)
			{
				rig.leftHand.transform.position = Head.TransformPoint(defaultLeftHandPosition) + mouseRay.direction * HAND_RANGE;
			}
			if (pointHandAtMouse)
			{
				rig.leftHand.transform.LookAt(mouseRay.origin + mouseRay.direction * 2f);
				rig.leftHand.transform.Rotate(-40f, 0f, 0f);
			}
		}
	}
}
