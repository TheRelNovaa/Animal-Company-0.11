using UnityEngine;

namespace AnimalCompany
{
	public class SinWobbler : MonoBehaviour
	{
		public Vector3 moveAmplitude = Vector3.zero;

		public Vector3 moveFrequency = Vector3.one;

		public Vector3 rotateAmplitude = Vector3.zero;

		public Vector3 rotateFrequency = Vector3.one;

		private Vector3 _initialPosition;

		private Quaternion _initialRotation;

		private void Start()
		{
			_initialPosition = transform.localPosition;
			_initialRotation = transform.localRotation;
		}

		private void Update()
		{
			float time = Time.time;
			transform.localPosition = _initialPosition + new Vector3(
				moveAmplitude.x * Mathf.Sin(time * moveFrequency.x),
				moveAmplitude.y * Mathf.Sin(time * moveFrequency.y),
				moveAmplitude.z * Mathf.Sin(time * moveFrequency.z));
			transform.localRotation = _initialRotation * Quaternion.Euler(
				rotateAmplitude.x * Mathf.Sin(time * rotateFrequency.x),
				rotateAmplitude.y * Mathf.Sin(time * rotateFrequency.y),
				rotateAmplitude.z * Mathf.Sin(time * rotateFrequency.z));
		}
	}
}
