using UnityEngine;

namespace AnimalCompany
{
	public class TriggerUtilities
	{
		public static bool TryGetNetPlayerFromCollider(Collider col, out NetPlayer netPlayer)
		{
			return col.TryGetComponent(out netPlayer);
		}

		public static bool TryGetItemFromCollider(Collider col, out GrabbableItem grabbableItem)
		{
			grabbableItem = col.attachedRigidbody != null ? col.attachedRigidbody.GetComponent<GrabbableItem>() : col.GetComponent<GrabbableItem>();
			return grabbableItem != null;
		}
	}
}
