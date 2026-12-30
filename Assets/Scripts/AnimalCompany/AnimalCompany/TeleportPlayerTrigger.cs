using UnityEngine;

namespace AnimalCompany
{
	public class TeleportPlayerTrigger : MonoBehaviour
	{
		public Transform teleportLocation;

		private void OnTriggerEnter(Collider other)
		{
			if (other.CompareTag("MainCamera"))
			{
				GorillaLocomotion.Player.Instance.playerController.Respawn(teleportLocation);
			}
		}
	}
}
