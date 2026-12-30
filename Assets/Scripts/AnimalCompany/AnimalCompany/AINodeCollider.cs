using UnityEngine;

namespace AnimalCompany
{
	public class AINodeCollider : MonoBehaviour
	{
		public int id;

		public void Setup(int id)
		{
			this.id = id;
		}

		private void OnDrawGizmos()
		{
			Gizmos.color = new Color(0.5f, 0.5f, 0.5f, 0.5f);
			Gizmos.DrawSphere(transform.position, 0.1f);
		}
	}
}
