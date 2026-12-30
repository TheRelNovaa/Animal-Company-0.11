using System;
using System.Runtime.InteropServices;
using Fusion;
using UnityEngine;

namespace AnimalCompany
{
	[Serializable]
	[StructLayout((LayoutKind)2, Size = 28)]
	public struct GrabbedInfo : INetworkStruct
	{
		[FieldOffset(0)]
		public Vector3 rootTranslation;

		[FieldOffset(12)]
		public Quaternion rootRotation;
	}
}
