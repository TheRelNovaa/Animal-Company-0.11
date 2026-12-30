using System;
using UnityEngine;

namespace AnimalCompany
{
	public class AnimalLabViewRotater : MonoBehaviour
	{
		public UIScrollWheel scrollWheel;

		public float sensitivity;

		private void Awake()
		{
			scrollWheel.onScroll = (Func<float, bool>)Delegate.Combine(scrollWheel.onScroll, new Func<float, bool>(OnTurn));
		}

		private bool OnTurn(float value)
		{
			transform.Rotate(Vector3.up, sensitivity * value);
			return true;
		}
	}
}
