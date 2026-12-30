using UnityEngine;

namespace AnimalCompany
{
	public class CystTether : MonoBehaviour
	{
		public CystController cyst;

		public void OnTriggerEnter(Collider other)
		{
			if (other.gameObject.layer == 6)
			{
				cyst.BreakTether(this, NetPlayer.localPlayer);
			}
		}
	}
}
