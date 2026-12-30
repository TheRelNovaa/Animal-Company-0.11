using System;
using Fusion;
using UnityEngine;
using UnityEngine.Scripting;

namespace AnimalCompany
{
	public class AttachedItemAnchor : NetworkBehaviour
	{
		public AttachedLocation location;

		[SerializeField]
		private bool _affectMovementWhileAttached = true;

		public Action<AttachedLocation, GrabbableItem> onGrabChanged;

		public Action<AttachedLocation, Collision, Vector3> onItemCollision;

		public Action<AttachedLocation, GrabbableItem> onGrabbedItemMassChanged;

		private Vector3 _currVelocity;

		private Vector3 _lastPosition;

		private GrabbableItem _cachedGrabbedItem;

		private GrabbableItem _rootGrabbableItem;

		public static Action<NetworkBehaviourId> onDespawned;

		[Networked]
		[OnChangedRender("HandleGrabbedItemChanged")]
		public NetworkBehaviourId grabbedItem { get; set; }

		public Vector3 velocity => _currVelocity;

		public GrabbableItem grabbableItem => _cachedGrabbedItem;

		public bool affectMovementWhileAttached => _affectMovementWhileAttached;

		public bool isHand => location == AttachedLocation.LeftHand || location == AttachedLocation.RightHand;

		public override void Spawned()
		{
			base.Spawned();
			HandleGrabbedItemChanged();
		}

		public override void Despawned(NetworkRunner runner, bool hasState)
		{
			base.Despawned(runner, hasState);
			ResetGrabbedItem();
			onDespawned?.Invoke(Id);
		}

		private void Awake()
		{
			if (location == AttachedLocation.Item)
			{
				_rootGrabbableItem = GetComponentInParent<GrabbableItem>();
				if (_rootGrabbableItem != null)
				{
					_rootGrabbableItem.onUpdatedView += HandleRootItemViewUpdated;
					_rootGrabbableItem.onUpdatedVisibility += HandleRootItemVisibleUpdated;
				}
			}
		}

		private void OnDestroy()
		{
			if (_rootGrabbableItem != null)
			{
				_rootGrabbableItem.onUpdatedView -= HandleRootItemViewUpdated;
				_rootGrabbableItem.onUpdatedVisibility -= HandleRootItemVisibleUpdated;
			}
		}

		private void Start()
		{
			_lastPosition = transform.position;
		}

		private void Update()
		{
			if (HasInputAuthority)
			{
				_currVelocity = (transform.position - _lastPosition) / Time.deltaTime;
				_lastPosition = transform.position;
			}
		}

		[Rpc(RpcSources.StateAuthority | RpcSources.InputAuthority, RpcTargets.StateAuthority)]
		public void RPC_TryGrabItem(NetworkBehaviourId objectID, bool forceAssign = false, bool playSFX = true, RpcInfo info = default(RpcInfo))
		{
			if (Runner.TryFindBehaviour(objectID, out GrabbableItem item) && (item.canGrab || forceAssign))
			{
				grabbedItem = item.Id;
				item.Grab(this, playSFX);
			}
		}

		[Rpc(RpcSources.StateAuthority | RpcSources.InputAuthority, RpcTargets.StateAuthority)]
		public void RPC_DropItem(NetworkBehaviourId objectID, Vector3 position, Quaternion rotation, Vector3 itemVelocity, Vector3 itemAngularVelocity, bool fromDeath, RpcInfo info = default(RpcInfo))
		{
			HandleDrop(objectID, position, rotation, itemVelocity, itemAngularVelocity, fromDeath);
		}

		[Rpc(RpcSources.StateAuthority | RpcSources.InputAuthority, RpcTargets.StateAuthority)]
		public void RPC_UnattachItem()
		{
			grabbedItem = NetworkBehaviourId.None;
		}

		private void HandleDrop(NetworkBehaviourId objectID, Vector3 position, Quaternion rotation, Vector3 velocity, Vector3 angularVelocity, bool fromDeath)
		{
			if (Runner.TryFindBehaviour(objectID, out GrabbableItem item) && item != null && item.Object != null && item.Object.IsValid && item.attachedAnchorId == Id)
			{
				item.Release(this, position, rotation, velocity, angularVelocity, true, fromDeath);
				grabbedItem = NetworkBehaviourId.None;
			}
		}

		public void ItemCollision(Collision collision, Vector3 velocity)
		{
			onItemCollision?.Invoke(location, collision, velocity);
		}

		private void HandleRootItemViewUpdated()
		{
			if (_cachedGrabbedItem != null && _cachedGrabbedItem != _rootGrabbableItem)
			{
				_cachedGrabbedItem.UpdateViewTransform();
			}
		}

		private void HandleRootItemVisibleUpdated()
		{
			if (_rootGrabbableItem != null && _cachedGrabbedItem != null)
			{
				_cachedGrabbedItem.isHidden = !_rootGrabbableItem.isVisible;
			}
		}

		private void ResetGrabbedItem()
		{
			if (_cachedGrabbedItem != null)
			{
				_cachedGrabbedItem.onGrabbedChanged -= HandleItemGrabChanged;
				_cachedGrabbedItem.onDespawned -= HandleItemDespawned;
			}
			_cachedGrabbedItem = null;
		}

		private void HandleGrabbedItemChanged()
		{
			ResetGrabbedItem();
			if (grabbedItem.IsValid)
			{
				Runner.TryFindBehaviour(grabbedItem, out _cachedGrabbedItem);
			}
			onGrabChanged?.Invoke(location, _cachedGrabbedItem);
			if (!HasStateAuthority)
			{
				return;
			}
			if (_cachedGrabbedItem != null)
			{
				_cachedGrabbedItem.onGrabbedChanged += HandleItemGrabChanged;
				_cachedGrabbedItem.onDespawned += HandleItemDespawned;
			}
			if (isHand)
			{
				PlayerController.instance.SetFingerUsage(location == AttachedLocation.LeftHand ? HandSide.Left : HandSide.Right, _cachedGrabbedItem != null ? _cachedGrabbedItem.lockedFingerUsage : FingerUsage.None);
			}
			else if (location == AttachedLocation.Back)
			{
				bool isEquipped = false;
				float fillAmount = 0f;
				if (_cachedGrabbedItem != null)
				{
					InventoryBag bag = _cachedGrabbedItem.GetComponent<InventoryBag>();
					if (bag != null)
					{
						fillAmount = bag.GetFilledAmount();
						isEquipped = true;
					}
				}
				PlayerController.instance.UpdateBackpack(isEquipped, fillAmount);
			}
		}

		private void HandleItemGrabChanged()
		{
			if (_cachedGrabbedItem.attachedAnchorId != Id)
			{
				RPC_UnattachItem();
			}
		}

		private void HandleItemDespawned(NetworkRunner runner)
		{
			if (runner.IsRunning)
			{
				RPC_UnattachItem();
			}
		}

		public void UpdatedItemMass()
		{
			if (_cachedGrabbedItem != null)
			{
				onGrabbedItemMassChanged?.Invoke(location, _cachedGrabbedItem);
			}
		}

		public void DropItemIfHolding(bool fromDeath = true)
		{
			if (Object != null && Object.IsValid && grabbedItem.IsValid)
			{
				DropWithThrowVelocity(Vector3.zero, fromDeath);
			}
		}

		public void RepositionItemIfHolding()
		{
			if (Object != null && Object.IsValid && grabbedItem.IsValid)
			{
				if (Runner.TryFindBehaviour(grabbedItem, out GrabbableItem item) && item != null && item.Object != null && item.Object.IsValid)
				{
					item.SnapToFollow();
				}
			}
		}

		public void UnattachItem()
		{
			RPC_UnattachItem();
		}

		public void DropWithThrowVelocity(Vector3 throwVelocity, bool fromDeath = false)
		{
			if (!grabbedItem.IsValid)
			{
				return;
			}
			Vector3 position = transform.position;
			Quaternion rotation = transform.rotation;
			Vector3 itemVelocity = throwVelocity;
			Vector3 itemAngularVelocity = Vector3.zero;
			if (_cachedGrabbedItem != null)
			{
				position = _cachedGrabbedItem.itemRigidbody.position;
				rotation = _cachedGrabbedItem.itemRigidbody.rotation;
				itemVelocity += _cachedGrabbedItem.itemRigidbody.velocity;
				itemAngularVelocity = _cachedGrabbedItem.itemRigidbody.angularVelocity;
				GorillaLocomotion.Player.CalculateClampedVelocity(ref itemVelocity, _cachedGrabbedItem.itemRigidbody.mass, 25f, 10f, 10f);
			}
			RPC_DropItem(grabbedItem, position, rotation, itemVelocity, itemAngularVelocity, fromDeath);
		}

	}
}
