using System;
using UnityEngine;

namespace AnimalCompany.AvatarSystem
{
	[Serializable]
	public class AttachmentPointData
	{
		public string name;

		public AvatarAttachmentPointType type;

		public Vector3 position;

		public Quaternion rotation;
	}
}
