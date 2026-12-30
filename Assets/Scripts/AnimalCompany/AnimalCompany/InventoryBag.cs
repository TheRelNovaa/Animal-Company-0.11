using System.Collections.Generic;
using Fusion;
using UnityEngine;
using UnityEngine.Scripting;

namespace AnimalCompany
{
	public class InventoryBag : NetworkBehaviour
	{
		[SerializeField]
		private GrabbableItem _grabbable;

		[SerializeField]
		private GameObject _openedTempView;

		[SerializeField]
		private Transform _entranceTransform;

		[SerializeField]
		private Transform _lidRootTransform;

		[SerializeField]
		private RandomSFX _openSFX;

		private int _tweenID;

		private const int CAPACITY = 10;

		private const float DEFAULT_MASS = 5f;

		[OnChangedRender("HandleIsOpenChanged")]
		[Networked]
		public bool isOpen { get; set; }

		[OnChangedRender("HandleContainedObjectsChanged")]
		[Capacity(10)]
		[Networked]
		private NetworkArray<NetworkId> containedObjects => default;

		[Networked]
		private TickTimer emptyingTimer { get; set; }

		private void Awake()
		{
			_grabbable.onUse += HandleToggleUse;
		}

		private void OnDestroy()
		{
			_grabbable.onUse -= HandleToggleUse;
			LeanTween.cancel(_tweenID);
		}

		public float GetFilledAmount()
		{
			int count = 0;
			for (int i = 0; i < containedObjects.Length; i++)
			{
				if (!containedObjects[i].IsValid)
				{
					break;
				}
				count++;
			}
			return count / (float)CAPACITY;
		}

		[Rpc(RpcSources.All, RpcTargets.StateAuthority)]
		public void RPC_ToggleOnOff()
		{
			isOpen = !isOpen;
			HandleIsOpenChanged();
		}

		private void HandleToggleUse()
		{
			RPC_ToggleOnOff();
		}

		private void HandleIsOpenChanged()
		{
			SFXManager.PlaySFX(_openSFX, transform.position, 1f);
			AnimateOpenClose();
		}

		private void HandleContainedObjectsChanged()
		{
			if (_grabbable.itemAnchor != null && _grabbable.itemAnchor.location == AttachedLocation.Back && _grabbable.itemAnchor.HasInputAuthority)
			{
				PlayerController.instance.UpdateBackpack(true, GetFilledAmount());
			}
		}

		private void AnimateOpenClose()
		{
			LeanTween.cancel(_tweenID);
			float startVal = _lidRootTransform.localRotation.eulerAngles.x;
			if (startVal > 180f)
			{
				startVal -= 360f;
			}
			float endVal = isOpen ? -90f : 0f;
			_tweenID = LeanTween.value(startVal, endVal, 0.3f).setEaseOutCirc().setOnUpdate((float val) =>
			{
				if (_lidRootTransform == null)
				{
					return;
				}
				_lidRootTransform.localRotation = Quaternion.Euler(val, 0f, 0f);
			}).setOnComplete(() =>
			{
				if (_lidRootTransform == null)
				{
					return;
				}
				_lidRootTransform.localRotation = Quaternion.Euler(endVal, 0f, 0f);
			}).id;
		}

		public override void Spawned()
		{
			base.Spawned();
			HandleIsOpenChanged();
			if (HasStateAuthority)
			{
				_grabbable.itemRigidbody.mass = DEFAULT_MASS;
			}
		}

		public override void Despawned(NetworkRunner runner, bool hasState)
		{
			base.Despawned(runner, hasState);
			if (!runner.IsShutdown)
			{
				RespawnOrDespawnContainedObjects();
			}
		}

		public override void FixedUpdateNetwork()
		{
			base.FixedUpdateNetwork();
			if (!HasStateAuthority || !isOpen)
			{
				return;
			}
			float upDot = Vector3.Dot(_entranceTransform.up, Vector3.up);
			if (upDot > 0.1f)
			{
				CheckToAddItem();
				emptyingTimer = TickTimer.None;
			}
			else if (upDot < -0.1f)
			{
				if (!containedObjects[0].IsValid)
				{
					return;
				}
				if (emptyingTimer.IsRunning)
				{
					if (!emptyingTimer.Expired(Runner))
					{
						return;
					}
					if (!CheckToEmptyItem())
					{
						return;
					}
				}
				emptyingTimer = TickTimer.CreateFromSeconds(Runner, 0.25f);
			}
		}

		public void Explode()
		{
			EmptyContents();
			Runner.Despawn(Object);
		}

		public void EmptyContents()
		{
			for (int i = 0; i < containedObjects.Length; i++)
			{
				CheckToEmptyItem();
			}
		}

		public List<GrabbableItem> GetContainedItems()
		{
			List<GrabbableItem> items = new List<GrabbableItem>();
			for (int i = 0; i < containedObjects.Length; i++)
			{
				if (containedObjects[i].IsValid)
				{
					NetworkObject networkObject = Runner.FindObject(containedObjects.Get(i));
					if (networkObject != null)
					{
						GrabbableItem item = networkObject.GetComponent<GrabbableItem>();
						if (item != null)
						{
							items.Add(item);
						}
					}
				}
			}
			return items;
		}

		private void RespawnOrDespawnContainedObjects()
		{
			for (int i = 0; i < containedObjects.Length; i++)
			{
				if (containedObjects[i].IsValid)
				{
					NetworkObject networkObject = Runner.FindObject(containedObjects.Get(i));
					if (networkObject != null)
					{
						GrabbableItem item = networkObject.GetComponent<GrabbableItem>();
						if (item != null)
						{
							item.RespawnOrDespawn();
						}
					}
				}
			}
		}

		private void UpdateMass(float mass)
		{
			if (_grabbable.itemRigidbody.mass != mass)
			{
				_grabbable.itemRigidbody.mass = mass;
				if (_grabbable.itemAnchor != null)
				{
					_grabbable.itemAnchor.UpdatedItemMass();
				}
			}
		}

		private bool CheckToEmptyItem()
		{
			int lastIndex = -1;
			float mass = DEFAULT_MASS;
			for (int i = 0; i < containedObjects.Length; i++)
			{
				NetworkId id = containedObjects.Get(i);
				if (id.IsValid)
				{
					NetworkObject contained = Runner.FindObject(id);
					lastIndex++;
					if (contained != null)
					{
						Rigidbody containedRigidbody = contained.GetComponent<Rigidbody>();
						if (containedRigidbody != null)
						{
							mass += containedRigidbody.mass;
						}
					}
				}
			}
			if (lastIndex < 0)
			{
				return false;
			}
			NetworkObject networkObject = Runner.FindObject(containedObjects.Get(lastIndex));
			if (networkObject != null)
			{
				networkObject.transform.position = _entranceTransform.position;
				networkObject.transform.rotation = _entranceTransform.rotation;
				GrabbableItem item = networkObject.GetComponent<GrabbableItem>();
				if (item != null)
				{
					item.RemoveFromBag(_entranceTransform.position);
					if (_grabbable.TryGetHandSide(out HandSide handSide))
					{
						XRInputManager.SendHapticImpulse(handSide, 0.15f, 0.1f);
					}
				}
				Rigidbody itemRigidbody = networkObject.GetComponent<Rigidbody>();
				if (itemRigidbody != null)
				{
					itemRigidbody.velocity = Vector3.zero;
					itemRigidbody.angularVelocity = Vector3.zero;
					mass -= itemRigidbody.mass;
				}
			}
			containedObjects.Set(lastIndex, default);
			UpdateMass(mass);
			return networkObject != null;
		}

		private void CheckToAddItem()
		{
			int count = 0;
			float mass = DEFAULT_MASS;
			for (int i = 0; i < containedObjects.Length; i++)
			{
				NetworkId id = containedObjects.Get(i);
				if (id.IsValid)
				{
					NetworkObject contained = Runner.FindObject(id);
					count++;
					if (contained != null)
					{
						Rigidbody containedRigidbody = contained.GetComponent<Rigidbody>();
						if (containedRigidbody != null)
						{
							mass += containedRigidbody.mass;
						}
					}
				}
			}
			if (count >= CAPACITY)
			{
				return;
			}
			Collider[] colliders = Physics.OverlapSphere(_entranceTransform.position, 0.1f, LayerManager.itemLayer);
			foreach (Collider collider in colliders)
			{
				Rigidbody itemRigidbody = collider.attachedRigidbody;
				if (itemRigidbody == null || itemRigidbody.gameObject == gameObject)
				{
					continue;
				}
				GrabbableItem item = itemRigidbody.GetComponent<GrabbableItem>();
				if (item != null && item.allowAddToBag && !item.attachedAnchorId.IsValid)
				{
					containedObjects.Set(count, item.Object.Id);
					float itemMass = itemRigidbody.mass;
					item.AddToBag(Id);
					mass += itemMass;
					if (_grabbable.TryGetHandSide(out HandSide handSide))
					{
						XRInputManager.SendHapticImpulse(handSide, 0.5f, 0.1f);
					}
					break;
				}
			}
			UpdateMass(mass);
		}

	}
}
