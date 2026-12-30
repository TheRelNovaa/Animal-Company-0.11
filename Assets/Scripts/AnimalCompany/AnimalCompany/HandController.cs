using UnityEngine.XR;
using AnimalCompany.AvatarSystem;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace AnimalCompany
{
	public class HandController : MonoBehaviour
	{
		[SerializeField]
		private AvatarArmature _avatarArmature;

		[SerializeField]
		private bool _isLeftHand;

		[SerializeField]
		private SphereCollider _indexFingerCollider;

		[SerializeField]
		private SphereCollider _thumbFingerCollider;

		[SerializeField]
		private SphereCollider _middleFingerCollider;

		private XRController _xrController;

		private bool _prevIsTracked;

		public XRController xrController => _xrController;

		public bool hasBeenTracked => _prevIsTracked;

		private void Awake()
		{
			_xrController = GetComponent<XRController>();
			_thumbFingerCollider.transform.SetParent(_avatarArmature.GetBone(_isLeftHand ? (AvatarBodyBones)10 : (AvatarBodyBones)22).GetChild(0), false);
			_thumbFingerCollider.transform.localPosition = new Vector3(0f, -_thumbFingerCollider.radius, 0f);
			_indexFingerCollider.transform.SetParent(_avatarArmature.GetBone(_isLeftHand ? (AvatarBodyBones)13 : (AvatarBodyBones)25).GetChild(0), false);
			_indexFingerCollider.transform.localPosition = new Vector3(0f, -_indexFingerCollider.radius, 0f);
			_middleFingerCollider.transform.SetParent(_avatarArmature.GetBone(_isLeftHand ? (AvatarBodyBones)16 : (AvatarBodyBones)28).GetChild(0), false);
			_middleFingerCollider.transform.localPosition = new Vector3(0f, -_middleFingerCollider.radius, 0f);
		}

		public void SetFingersExtended(bool thumbExtended, bool indexExtended, bool middleExtended)
		{
			_thumbFingerCollider.enabled = thumbExtended;
			_indexFingerCollider.enabled = indexExtended;
			_middleFingerCollider.enabled = middleExtended && !indexExtended;
		}

		public void UpdateIsTracking(Transform head)
		{
			if (Application.isEditor || _prevIsTracked)
			{
				return;
			}
			bool isTracked = _xrController.currentControllerState.isTracked;
			if (!isTracked)
			{
				Vector3 forward = head.forward.Flatten().normalized;
				Vector3 position = head.transform.position - Vector3.up * 0.35f;
				Vector3 side = head.right.Flatten().normalized * (_xrController.controllerNode == XRNode.RightHand ? 1f : -1f);
				_xrController.transform.position = position + forward * 0.1f + side * 0.08f;
				_xrController.transform.rotation = Quaternion.LookRotation((forward - side).normalized, (Vector3.up - side - forward * 2f).normalized);
			}
			_prevIsTracked = isTracked;
		}

		[ContextMenu("Test Primary Button")]
		private void TestPrimaryButton()
		{
			(_xrController.controllerNode == XRNode.LeftHand ? XRInputManager.onLeftPrimaryButtonPressed : XRInputManager.onRightPrimaryButtonPressed)?.Invoke();
		}

		[ContextMenu("Test Secondary Button")]
		private void TestSecondaryButton()
		{
			(_xrController.controllerNode == XRNode.LeftHand ? XRInputManager.onLeftSecondaryButtonPressed : XRInputManager.onRightSecondaryButtonPressed)?.Invoke();
		}

		[ContextMenu("Test Trigger")]
		private void TestTrigger()
		{
			(_xrController.controllerNode == XRNode.LeftHand ? XRInputManager.onLeftTriggerButtonPressed : XRInputManager.onRightTriggerButtonPressed)?.Invoke();
		}
	}
}
