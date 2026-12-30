using UnityEngine;

namespace AnimalCompany.AvatarSystem
{
	public class AvatarArmature : MonoBehaviour
	{
		public Transform[] bones;

		public Transform GetBone(AvatarBodyBones boneType)
		{
			return bones[(int)boneType - 1];
		}
	}
}
