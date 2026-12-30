using System;
using System.Runtime.InteropServices;
using Fusion;

namespace AnimalCompany
{
	[Serializable]
	[StructLayout((LayoutKind)2, Size = 24)]
	public struct FingerValues : INetworkStruct
	{
		[FieldOffset(0)]
		public float leftThumbValue;

		[FieldOffset(4)]
		public float leftIndexValue;

		[FieldOffset(8)]
		public float leftMiddleValue;

		[FieldOffset(12)]
		public float rightThumbValue;

		[FieldOffset(16)]
		public float rightIndexValue;

		[FieldOffset(20)]
		public float rightMiddleValue;
	}
}
