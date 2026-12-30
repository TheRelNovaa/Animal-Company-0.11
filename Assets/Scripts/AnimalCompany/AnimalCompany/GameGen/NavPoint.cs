using UnityEngine;

namespace AnimalCompany.GameGen
{
	[RequireComponent(typeof(SphereCollider))]
	public class NavPoint : MonoBehaviour
	{
		public bool respawnable = true;

		[Tooltip("When spawning mobs, they will be placed within this radius of the nav point.")]
		public float respawnableRadius = 0.75f;

		[HideInInspector]
		public Vector3 position;

		private void OnEnable()
		{
			position = transform.position;
		}

		public Vector3 GetSpawnPosition()
		{
			return transform.position + UnityEngine.Random.insideUnitSphere * respawnableRadius;
		}

		private void OnDrawGizmos()
		{
			Gizmos.color = Color.yellow;
			Gizmos.color = new Color(Gizmos.color.r, Gizmos.color.g, Gizmos.color.b, 0.1f);
			Gizmos.DrawLine(transform.position, transform.position + Vector3.up);
			Gizmos.color = new Color(Gizmos.color.r, Gizmos.color.g, Gizmos.color.b, 0.35f);
			Gizmos.DrawWireSphere(transform.position, respawnableRadius);
		}

		private void OnDrawGizmosSelected()
		{
			Gizmos.color = Color.yellow;
			Gizmos.color = new Color(Gizmos.color.r, Gizmos.color.g, Gizmos.color.b, 1f);
			Gizmos.DrawLine(transform.position, transform.position + Vector3.up);
			Gizmos.color = respawnable ? Color.green : Color.red;
			Gizmos.DrawSphere(transform.position, 0.1f);
		}
	}
}
