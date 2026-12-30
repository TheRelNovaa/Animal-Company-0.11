using System;

namespace Fusion.XR.Host.Rig
{
	[Serializable]
	public struct HandCommand : INetworkStruct
	{
		public float thumbTouchedCommand;

		public float indexTouchedCommand;

		public float gripCommand;

		public float triggerCommand;

		public int poseCommand;

		public float pinchCommand;
	}
}
