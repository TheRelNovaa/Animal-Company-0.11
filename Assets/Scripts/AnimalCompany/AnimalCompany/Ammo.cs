using System;
using UnityEngine;

namespace AnimalCompany
{
	public class Ammo : MonoBehaviour
	{
		private GrabbableItem _grabbable;

		private LayerMask _gunCheckLayerMask;

		private void Awake()
		{
			_gunCheckLayerMask = LayerManager.itemHeldLayer | LayerManager.itemLayer;
			_grabbable = GetComponent<GrabbableItem>();
			_grabbable.onUse = (Action)Delegate.Combine(_grabbable.onUse, new Action(HandleOnUse));
		}

		private void OnDestroy()
		{
			_grabbable.onUse = (Action)Delegate.Remove(_grabbable.onUse, new Action(HandleOnUse));
		}

		private void HandleOnUse()
		{
			if (CheckAndReload())
			{
				_grabbable.RespawnOrDespawn();
			}
		}

		private bool CheckAndReload()
		{
			Collider[] colliders = Physics.OverlapSphere(transform.position, 0.25f, _gunCheckLayerMask);
			Array.Sort(colliders, (a, b) => Vector3.Distance(a.transform.position, transform.position).CompareTo(Vector3.Distance(b.transform.position, transform.position)));
			foreach (Collider collider in colliders)
			{
				Shotgun shotgun = collider.attachedRigidbody != null ? collider.attachedRigidbody.GetComponent<Shotgun>() : null;
				if (shotgun != null)
				{
					shotgun.RPC_Reload();
					return true;
				}
			}
			return false;
		}
	}
}
