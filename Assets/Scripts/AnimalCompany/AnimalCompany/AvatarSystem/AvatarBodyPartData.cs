using AnimalCompany.API;
using UnityEngine;

namespace AnimalCompany.AvatarSystem
{
	public class AvatarBodyPartData : ScriptableObject
	{
		public ApiAvatarItemType itemType;

		public AvatarRawBodyPartType partType;

		public Vector3 position;

		public Quaternion rotation;

		public Mesh mesh;

		public Material[] materials;

		public AvatarBodyBoneData[] bones;

		public Vector3[] cage;

		public AttachmentPointData[] attachmentPoints;

		[Header("Head Part Only")]
		public Vector3 eyePositionLeft;

		public Vector3 eyePositionRight;

		[Header("Tail Part Only")]
		public TailBoneData[] tailBones;
	}
}
