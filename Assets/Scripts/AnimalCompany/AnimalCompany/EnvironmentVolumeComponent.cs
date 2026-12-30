using UnityEngine;

namespace AnimalCompany
{
	[ExecuteAlways]
	[RequireComponent(typeof(Collider))]
	public class EnvironmentVolumeComponent : MonoBehaviour
	{
		public EnvironmentVolumeProfile profile;

		private Collider _volumeCollider;

		public Collider volumeCollider
		{
			get
			{
				if (_volumeCollider == null)
				{
					_volumeCollider = GetComponent<Collider>();
				}
				return _volumeCollider;
			}
		}

		private void OnTriggerEnter(Collider other)
		{
			if (other.CompareTag("MainCamera"))
			{
				EnvironmentVolumeManager.SetEnvironmentProfile(profile);
			}
		}
	}
}
