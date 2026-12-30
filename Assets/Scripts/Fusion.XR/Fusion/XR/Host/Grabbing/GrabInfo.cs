using System;
using UnityEngine;

namespace Fusion.XR.Host.Grabbing
{
	[Serializable]
	public struct GrabInfo : INetworkStruct
	{
		public NetworkBehaviourId grabbedObjectId;

		public Vector3 localPositionOffset;

		public Quaternion localRotationOffset;

		public Vector3 ungrabPosition;

		public Quaternion ungrabRotation;

		public Vector3 ungrabVelocity;

		public Vector3 ungrabAngularVelocity;
	}
}
