using System.Runtime.InteropServices;
using Fusion;
using UnityEngine;

namespace AnimalCompany
{
	[StructLayout((LayoutKind)2, Size = 168)]
	public struct NetPlayerInput : INetworkInput
	{
		[FieldOffset(0)]
		public Vector3 bodyPosition;

		[FieldOffset(12)]
		public Quaternion bodyRotation;

		[FieldOffset(28)]
		public Vector3 headPosition;

		[FieldOffset(40)]
		public Quaternion headRotation;

		[FieldOffset(56)]
		public Vector3 rightHandPosition;

		[FieldOffset(68)]
		public Quaternion rightHandRotation;

		[FieldOffset(84)]
		public Vector3 leftHandPosition;

		[FieldOffset(96)]
		public Quaternion leftHandRotation;

		[FieldOffset(112)]
		public Vector3 leftControllerPosition;

		[FieldOffset(124)]
		public Quaternion leftControllerRotation;

		[FieldOffset(140)]
		public Vector3 rightControllerPosition;

		[FieldOffset(152)]
		public Quaternion rightControllerRotation;
	}
}
