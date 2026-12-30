using System;
using Fusion;
using UnityEngine;

namespace AnimalCompany
{
	public class Crossbow : NetworkBehaviour
	{
		[SerializeField]
		private AttachedItemAnchor _attachAnchor;

		[SerializeField]
		private MeshRenderer _meshRenderer;

		[SerializeField]
		private RandomSFX _sfxLoad;

		[SerializeField]
		private RandomSFX _sfxFire;

		private GrabbableItem _grabbable;

		private float _pull;

		private float _pullVelocity;

		private readonly int _stretchMtxAttr = Shader.PropertyToID("_StretchMtx");

		private const float STIFFNESS = 400f;

		private const float DAMPENING = 5f;

		private const float PULLED_BACK_POS = 0.46f;

		private void Awake()
		{
			_grabbable = GetComponent<GrabbableItem>();
			_grabbable.onTriggerUse = (Action)Delegate.Combine(_grabbable.onTriggerUse, new Action(HandleTriggerUse));
			_grabbable.onUse = (Action)Delegate.Combine(_grabbable.onUse, new Action(HandleUse));
			_attachAnchor.onGrabChanged = (Action<AttachedLocation, GrabbableItem>)Delegate.Combine(_attachAnchor.onGrabChanged, new Action<AttachedLocation, GrabbableItem>(HandleAttachedChanged));
			UpdateStringView();
		}

		private void OnDestroy()
		{
			_grabbable.onTriggerUse = (Action)Delegate.Remove(_grabbable.onTriggerUse, new Action(HandleTriggerUse));
			_grabbable.onUse = (Action)Delegate.Remove(_grabbable.onUse, new Action(HandleUse));
			_attachAnchor.onGrabChanged = (Action<AttachedLocation, GrabbableItem>)Delegate.Remove(_attachAnchor.onGrabChanged, new Action<AttachedLocation, GrabbableItem>(HandleAttachedChanged));
		}

		private void HandleTriggerUse()
		{
			Vector3 velocity = transform.forward * 35f;
			if (_attachAnchor.grabbableItem != null)
			{
				GorillaLocomotion.Player.CalculateClampedVelocity(ref velocity, _attachAnchor.grabbableItem.itemRigidbody.mass, 35f, 8f, 5f);
			}
			if (ReleaseIfHeld(velocity))
			{
				SFXManager.PlaySFXAsRPC(_sfxFire, transform.position, 1f);
			}
		}

		private void HandleUse()
		{
			ReleaseIfHeld(Vector3.zero);
		}

		private void HandleAttachedChanged(AttachedLocation location, GrabbableItem item)
		{
			if (HasStateAuthority && item != null)
			{
				SFXManager.PlaySFXAsRPC(_sfxLoad, transform.position, 1f);
			}
		}

		private bool ReleaseIfHeld(Vector3 velocity)
		{
			if (!_attachAnchor.grabbedItem.IsValid)
			{
				return false;
			}
			_attachAnchor.RPC_DropItem(_attachAnchor.grabbedItem, _attachAnchor.transform.position, _attachAnchor.transform.rotation, velocity, Vector3.zero, false);
			_attachAnchor.RPC_UnattachItem();
			return true;
		}

		private void Update()
		{
			UpdatePull();
		}

		private void UpdatePull()
		{
			if (Object == null || !Object.IsValid || !_grabbable.isAttached)
			{
				return;
			}
			float target = _attachAnchor.grabbedItem.IsValid ? PULLED_BACK_POS : 0f;
			_pullVelocity += Time.deltaTime * ((target - _pull) * STIFFNESS + _pullVelocity * -DAMPENING);
			float pull = Mathf.Clamp(_pull + _pullVelocity * Time.deltaTime, -2f, PULLED_BACK_POS);
			if (Mathf.Abs(pull - _pull) > 0.001f)
			{
				_pull = pull;
				UpdateStringView();
			}
		}

		private void UpdateStringView()
		{
			_meshRenderer.material.SetMatrix(_stretchMtxAttr, Matrix4x4.TRS(Vector3.forward * _pull, Quaternion.identity, Vector3.one));
		}

	}
}
