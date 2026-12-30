using System;
using System.Runtime.InteropServices;
using Fusion;
using UnityEngine;

namespace AnimalCompany
{
	[Serializable]
	[StructLayout((LayoutKind)2, Size = 32)]
	public struct SpawnInfo : INetworkStruct
	{
		[FieldOffset(0)]
		public Vector3 position;

		[FieldOffset(12)]
		public Quaternion rotation;

		[FieldOffset(28)]
		public bool isSetup;
	}
}
