using System;
using UnityEngine;

namespace AnimalCompany
{
	public class TriggerDetector : MonoBehaviour
	{
		public Action<Collider> onTriggerEnter;

		private void OnTriggerEnter(Collider collider)
		{
			onTriggerEnter?.Invoke(collider);
		}
	}
}
