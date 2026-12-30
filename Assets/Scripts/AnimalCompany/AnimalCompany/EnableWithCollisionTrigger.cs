using System;
using UnityEngine;

namespace AnimalCompany
{
	public class EnableWithCollisionTrigger : MonoBehaviour
	{
		public GameObject[] targets;

		public CollisionTrigger trigger;

		private void Start()
		{
			trigger.onTriggerEnter = (Action<Collider>)Delegate.Combine(trigger.onTriggerEnter, (Action<Collider>)(col =>
			{
				foreach (GameObject target in targets)
				{
					target.SetActive(true);
				}
			}));
			trigger.onTriggerExit = (Action<Collider>)Delegate.Combine(trigger.onTriggerExit, (Action<Collider>)(col =>
			{
				foreach (GameObject target in targets)
				{
					target.SetActive(false);
				}
			}));
		}
	}
}
