using System;
using UnityEngine;

namespace AnimalCompany
{
	public class DebouncedPlaySFX : MonoBehaviour
	{
		public CollisionTrigger collisionTrigger;

		public AudioSource audioSource;

		public float debounceTime;

		private float lastPlayedTime;

		private void Awake()
		{
			lastPlayedTime = -debounceTime;
		}

		private void OnEnable()
		{
			if (collisionTrigger != null)
			{
				collisionTrigger.onTriggerEnter = (Action<Collider>)Delegate.Combine(collisionTrigger.onTriggerEnter, new Action<Collider>(PlaySFX));
			}
		}

		private void OnDisable()
		{
			if (collisionTrigger != null)
			{
				collisionTrigger.onTriggerEnter = (Action<Collider>)Delegate.Remove(collisionTrigger.onTriggerEnter, new Action<Collider>(PlaySFX));
			}
		}

		private void PlaySFX(Collider other)
		{
			if (other.gameObject.layer == 6 && Time.time >= lastPlayedTime + debounceTime)
			{
				audioSource.Play();
				lastPlayedTime = Time.time;
			}
		}
	}
}
