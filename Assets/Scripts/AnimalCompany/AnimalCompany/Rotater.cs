using UnityEngine;

namespace AnimalCompany
{
	public class Rotater : MonoBehaviour
	{
		public Vector3 rotationSpeed = Vector3.zero;

		private void Update()
		{
			transform.Rotate(rotationSpeed * Time.deltaTime);
		}
	}
}
