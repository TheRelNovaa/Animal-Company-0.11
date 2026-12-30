using Fusion;
using UnityEngine;

namespace AnimalCompany
{
	public class StickyItem : NetworkBehaviour
	{
		private GrabbableItem _grabbable;

		[SerializeField]
		private NetworkObject _stickyPointPrefab;

		public bool isStuck => _grabbable.stuckAnchorId.IsValid && Runner.Exists(_grabbable.stuckAnchorId);

		private void Awake()
		{
			_grabbable = GetComponent<GrabbableItem>();
		}

		public void Stick(Vector3 position, Quaternion rotation, Transform parent, bool release = false)
		{
			NetworkObject anchor = Runner.Spawn(_stickyPointPrefab, position, rotation);
			anchor.transform.parent = parent;
			_grabbable.SetStuckAnchorId(anchor, release);
		}

		public void Unstick()
		{
			_grabbable.ResetStuckAnchor();
		}

	}
}
