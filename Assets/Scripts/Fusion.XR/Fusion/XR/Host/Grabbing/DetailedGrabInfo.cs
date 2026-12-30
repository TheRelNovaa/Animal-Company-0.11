using System;

namespace Fusion.XR.Host.Grabbing
{
	[Serializable]
	public struct DetailedGrabInfo : INetworkStruct
	{
		public PlayerRef grabbingUser;

		public NetworkBehaviourId grabberId;

		public GrabInfo grabInfo;
	}
}
