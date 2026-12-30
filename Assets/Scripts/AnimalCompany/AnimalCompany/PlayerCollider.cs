using System;
using UnityEngine;

namespace AnimalCompany
{
	public class PlayerCollider : MonoBehaviour
	{
		private const int LOCAL_PLAYER_LAYER = 6;

		public Action<PlayerController> onPlayerCollisionEnter;

		private void OnTriggerEnter(Collider other)
		{
			if (other.gameObject.layer == LOCAL_PLAYER_LAYER && other.gameObject.TryGetComponent(out GorillaLocomotion.Player player))
			{
				onPlayerCollisionEnter?.Invoke(player.playerController);
			}
		}
	}
}
