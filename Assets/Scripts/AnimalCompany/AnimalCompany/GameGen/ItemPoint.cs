using UnityEngine;

namespace AnimalCompany.GameGen
{
	public class ItemPoint : MonoBehaviour
	{
		public ItemPointSize size;

		[HideInInspector]
		public bool used;

		private void OnDrawGizmos()
		{
			Gizmos.color = new Color(1f, 1f, 1f, 0.1f);
			Vector3 boxSize = size.GetSize();
			Gizmos.matrix = transform.localToWorldMatrix;
			Gizmos.DrawWireCube(Vector3.up * boxSize.y * 0.5f, boxSize);
		}

		private void OnDrawGizmosSelected()
		{
			Gizmos.color = new Color(1f, 1f, 1f, 1f);
			Vector3 boxSize = size.GetSize();
			Gizmos.matrix = transform.localToWorldMatrix;
			Gizmos.DrawWireCube(Vector3.up * boxSize.y * 0.5f, boxSize);
		}

		public Vector3 GetCenterPosition()
		{
			return transform.position + Vector3.up * size.GetSize().y * 0.5f;
		}
	}
}
