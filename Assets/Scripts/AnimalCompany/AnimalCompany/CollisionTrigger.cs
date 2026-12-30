using System;
using UnityEngine;

namespace AnimalCompany
{
	public class CollisionTrigger : MonoBehaviour
	{
		public enum TargetType
		{
			LocalPlayer = 0,
			Item = 1
		}

		public Action<Collider> onTriggerEnter;

		public Action<Collider> onTriggerExit;

		[SerializeField]
		private TargetType _targetType;

		private void OnTriggerEnter(Collider other)
		{
			onTriggerEnter?.Invoke(other);
		}

		private void OnTriggerExit(Collider other)
		{
			onTriggerExit?.Invoke(other);
		}

		private void OnValidate()
		{
			switch (_targetType)
			{
				case TargetType.LocalPlayer:
					gameObject.layer = LayerManager.LAYER_LOCALPLAYERONLYTRIGGER;
					break;
				case TargetType.Item:
					gameObject.layer = LayerManager.LAYER_ITEMONLY;
					break;
			}
			foreach (Collider collider in GetComponentsInChildren<Collider>())
			{
				collider.isTrigger = true;
			}
		}
	}
}
