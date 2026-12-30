using AnimalCompany.API;
using AnimalCompany.AvatarSystem;
using UnityEngine;

namespace AnimalCompany
{
	public class AvatarAccessoryData : ScriptableObject
	{
		public ApiAvatarItemType itemType;

		public AccessorySlotType slotType;

		public bool isFittedAccessory;

		public Vector3 position;

		public Quaternion rotation;

		public Mesh mesh;

		public Material material;

		public AttachmentPointData attachment;

		public AvatarCageData cageData;

		public GarmentRefitPreProcessResult refitData;

		public AvatarBodyBones[] bones;
	}
}
