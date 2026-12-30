using UnityEngine;

namespace Fusion.XR.Host.Rig
{
	[RequireComponent(typeof(NetworkTransform))]
	public class NetworkHeadset : NetworkBehaviour
	{
		[HideInInspector]
		public NetworkTransform networkTransform;

		private void Awake()
		{
			if (networkTransform == null)
			{
				networkTransform = GetComponent<NetworkTransform>();
			}
		}
	}
}
