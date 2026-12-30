using UnityEngine;

namespace AnimalCompany
{
	public class SinRotater : MonoBehaviour
	{
		public float strength = 15f;

		public float speed = 1f;

		private void Update()
		{
			transform.localRotation = Quaternion.Euler(0f, 0f, strength * Mathf.Sin(Time.time * speed));
		}
	}
}
