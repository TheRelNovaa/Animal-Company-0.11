using System;
using Fusion;
using UnityEngine;

namespace AnimalCompany
{
	public class HandInteractor : NetworkBehaviour
	{
		[SerializeField]
		private HandSide _handSide;

		[SerializeField]
		private LayerMask _grabbableLayerMask;

		private AttachedItemAnchor _itemAnchor;

		private NetPlayer _netPlayer;

		public HandSide handSide => _handSide;

		public AttachedItemAnchor itemAnchor => _itemAnchor;

		public override void Spawned()
		{
			base.Spawned();
			if (HasInputAuthority)
			{
				if (_handSide == HandSide.Right)
				{
					XRInputManager.onRightPrimaryButtonPressed += HandleGrabButtonPressed;
					XRInputManager.onRightGripButtonPressed += HandleAltGrabButtonPressed;
					XRInputManager.onRightTriggerButtonPressed += HandleAltGrabButtonPressed;
				}
				else
				{
					XRInputManager.onLeftPrimaryButtonPressed += HandleGrabButtonPressed;
					XRInputManager.onLeftGripButtonPressed += HandleAltGrabButtonPressed;
					XRInputManager.onLeftTriggerButtonPressed += HandleAltGrabButtonPressed;
				}
			}
		}

		public override void Despawned(NetworkRunner runner, bool hasState)
		{
			base.Despawned(runner, hasState);
			XRInputManager.onRightPrimaryButtonPressed -= HandleGrabButtonPressed;
			XRInputManager.onRightGripButtonPressed -= HandleAltGrabButtonPressed;
			XRInputManager.onRightTriggerButtonPressed -= HandleAltGrabButtonPressed;
			XRInputManager.onLeftPrimaryButtonPressed -= HandleGrabButtonPressed;
			XRInputManager.onLeftGripButtonPressed -= HandleAltGrabButtonPressed;
			XRInputManager.onLeftTriggerButtonPressed -= HandleAltGrabButtonPressed;
		}

		private void Awake()
		{
			_itemAnchor = GetComponent<AttachedItemAnchor>();
			_netPlayer = GetComponentInParent<NetPlayer>();
		}

		[ContextMenu("Test Grab")]
		public void TestGrab()
		{
			HandleGrabButtonPressed();
		}

		private bool IsByBackAttachment()
		{
			return (transform.position - PlayerController.instance.backAttachAnchor.position).sqrMagnitude < 0.25f;
		}

		private bool ReattachToAnchorIfFree(AttachedItemAnchor anchor)
		{
			if (anchor.grabbedItem.IsValid)
			{
				return false;
			}
			NetworkBehaviourId itemID = _itemAnchor.grabbedItem;
			_itemAnchor.RPC_UnattachItem();
			anchor.RPC_TryGrabItem(itemID, true);
			return true;
		}

		private bool CheckAndAttach()
		{
			if (!HasInputAuthority || _itemAnchor.grabbableItem == null)
			{
				return false;
			}
			if (_itemAnchor.grabbableItem.allowAttachToBack)
			{
				if (!IsByBackAttachment() || _netPlayer.backItemAttachAnchor.grabbedItem.IsValid)
				{
					return false;
				}
				NetworkBehaviourId itemID = _itemAnchor.grabbedItem;
				_itemAnchor.RPC_UnattachItem();
				_netPlayer.backItemAttachAnchor.RPC_TryGrabItem(itemID, true);
				return true;
			}
			if (!_itemAnchor.grabbableItem.allowAttachToItem)
			{
				return false;
			}
			Collider[] colliders = Physics.OverlapSphere(transform.position, 0.2f, LayerManager.itemHeldLayer | LayerManager.itemLayer, QueryTriggerInteraction.Collide);
			foreach (Collider collider in colliders)
			{
				AttachedItemAnchor anchor = collider.GetComponent<AttachedItemAnchor>();
				if (anchor != null && anchor != _itemAnchor)
				{
					if (anchor.location == AttachedLocation.Item && anchor.GetComponentInParent<GrabbableItem>() == _itemAnchor.grabbableItem)
					{
						continue;
					}
					if (ReattachToAnchorIfFree(anchor))
					{
						return true;
					}
				}
			}
			return false;
		}

		private void HandleGrabButtonPressed()
		{
			if (_itemAnchor.grabbedItem.IsValid)
			{
				if (!CheckAndAttach())
				{
					XRInputManager.SendHapticImpulse(_handSide, 0.3f, 0.07f);
					_itemAnchor.DropWithThrowVelocity(_itemAnchor.velocity);
				}
			}
			else
			{
				CheckAndTryGrab();
			}
		}

		private void HandleAltGrabButtonPressed()
		{
			if (!_itemAnchor.grabbedItem.IsValid)
			{
				CheckAndTryGrab();
			}
		}

		private void CheckAndTryGrab()
		{
			if (IsByBackAttachment() && _netPlayer.backItemAttachAnchor.grabbedItem.IsValid)
			{
				NetworkBehaviourId itemID = _netPlayer.backItemAttachAnchor.grabbedItem;
				_netPlayer.backItemAttachAnchor.RPC_UnattachItem();
				XRInputManager.SendHapticImpulse(_handSide, 0.3f, 0.07f);
				_itemAnchor.RPC_TryGrabItem(itemID, true);
				return;
			}
			Collider[] colliders = Physics.OverlapSphere(transform.position, 0.5f, _grabbableLayerMask, QueryTriggerInteraction.Ignore);
			Array.Sort(colliders, (a, b) => Vector3.Distance(a.transform.position, transform.position).CompareTo(Vector3.Distance(b.transform.position, transform.position)));
			foreach (Collider collider in colliders)
			{
				GrabbableItem item = collider.attachedRigidbody != null ? collider.attachedRigidbody.GetComponent<GrabbableItem>() : collider.GetComponent<GrabbableItem>();
				if (item != null)
				{
					XRInputManager.SendHapticImpulse(_handSide, 0.3f, 0.07f);
					_itemAnchor.RPC_TryGrabItem(item.Id);
					return;
				}
			}
		}

	}
}
