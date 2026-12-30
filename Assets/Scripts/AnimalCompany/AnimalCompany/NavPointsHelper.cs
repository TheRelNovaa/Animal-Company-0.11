using AnimalCompany.GameGen;
using UnityEngine;

namespace AnimalCompany
{
	public class NavPointsHelper : MonoBehaviour
	{
		public int zoneId;

		public Vector3 direction = Vector3.forward;

		public Vector3 directionPoint = Vector3.zero;

		[ContextMenu("ApplyRotation")]
		public void ApplyRotation()
		{
			foreach (NavPoint navPoint in GetNavPoints())
			{
				navPoint.transform.rotation = Quaternion.LookRotation(direction);
			}
		}

		[ContextMenu("ApplyRotaionTowardsPoint")]
		public void ApplyRotaionTowardsPoint()
		{
			foreach (NavPoint navPoint in GetNavPoints())
			{
				Vector3 toPoint = directionPoint - navPoint.transform.position;
				toPoint.y = 0f;
				navPoint.transform.rotation = Quaternion.LookRotation(toPoint);
			}
		}

		[ContextMenu("ApplyLayer")]
		public void ApplyLayer()
		{
			foreach (NavPoint navPoint in GetNavPoints())
			{
				navPoint.gameObject.layer = LayerManager.LAYER_NAVPOINT;
			}
		}

		[ContextMenu("StickToGround")]
		public void StickToGround()
		{
			foreach (NavPoint navPoint in GetNavPoints())
			{
				if (Physics.Raycast(navPoint.transform.position + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 1000f, LayerManager.environmentLayer))
				{
					navPoint.transform.position = hit.point + Vector3.up * 0.1f;
				}
			}
		}

		private NavPoint[] GetNavPoints()
		{
			return GetComponentsInChildren<NavPoint>(true);
		}
	}
}
