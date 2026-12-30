using System.Collections.Generic;
using UnityEngine;

namespace AnimalCompany
{
	public class TeleportTarget : MonoBehaviour
	{
		public static Dictionary<TeleTarget, Transform> teleportTargets = new Dictionary<TeleTarget, Transform>();

		public TeleTarget target;

		private void Awake()
		{
			if (teleportTargets.ContainsKey(target))
			{
				Debug.LogWarning("Teleport target already exists for " + target.ToString());
				return;
			}
			teleportTargets.Add(target, transform);
		}

		private void OnDestroy()
		{
			if (teleportTargets.ContainsKey(target))
			{
				teleportTargets.Remove(target);
			}
		}

		public static bool TryGetTeleportTarget(TeleTarget target, out Transform transform)
		{
			return teleportTargets.TryGetValue(target, out transform);
		}
	}
}
