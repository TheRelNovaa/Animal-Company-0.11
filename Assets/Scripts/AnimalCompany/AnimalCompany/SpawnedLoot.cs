using System;
using System.Runtime.InteropServices;
using Fusion;

namespace AnimalCompany
{
	[Serializable]
	[StructLayout((LayoutKind)2, Size = 12)]
	public struct SpawnedLoot : INetworkStruct
	{
		[FieldOffset(0)]
		public NetworkId netId;

		[FieldOffset(4)]
		public byte itemPointId;

		[FieldOffset(8)]
		public byte connectionId;
	}
}
