using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace AnimalCompany
{
	public class KillPlayerTrigger : MonoBehaviour
	{
		private const string COMPONENT_NAME = "KillPlayerTrigger";

		public RandomSFX deathSFX;

		private bool _isPlayerInTrigger;

		private float _timeToDie;

		private float _timer;

		private void Update()
		{
			if (!_isPlayerInTrigger)
			{
				return;
			}
			_timer += Time.deltaTime;
			if (_timer >= _timeToDie)
			{
				_timer = 0f;
				_isPlayerInTrigger = false;
				GorillaLocomotion.Player.Instance.playerController.PlayerDie(deathSFX, COMPONENT_NAME);
			}
		}

		private void OnTriggerEnter(Collider other)
		{
			if (other.CompareTag("MainCamera"))
			{
				_isPlayerInTrigger = true;
				_timer = 0f;
			}
			else if (TriggerUtilities.TryGetItemFromCollider(other, out GrabbableItem item))
			{
				if (item.CompareTag("Backpack") && item.TryGetComponent(out InventoryBag bag))
				{
					List<GrabbableItem> containedItems = bag.GetContainedItems();
					bag.EmptyContents();
					foreach (GrabbableItem containedItem in containedItems)
					{
						containedItem.RespawnOrDespawn();
					}
				}
				item.RespawnOrDespawn();
			}
			else if (other.attachedRigidbody.TryGetComponent(out MobController mob))
			{
				mob.Hit(int.MaxValue, transform.position, null, null, Vector3.zero, COMPONENT_NAME, NetworkBehaviourId.None);
			}
		}

		private void OnTriggerExit(Collider other)
		{
			if (other.CompareTag("MainCamera"))
			{
				_isPlayerInTrigger = false;
			}
		}
	}
}
