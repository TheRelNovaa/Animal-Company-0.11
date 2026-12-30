using System.Collections.Generic;
using UnityEngine;

namespace AnimalCompany.AvatarSystem
{
	public class AvatarSystemCatalog : ScriptableObject
	{
		public Vector3[] baseCageMeshVertices;

		public int[] baseCageMeshTriangles;

		public AttachmentPointData[] baseCageAttachmentPoints;

		public AvatarArmature baseSkeletonArmature;

		public AvatarBodyPartData[] bodyParts;

		public AvatarAccessoryData[] accessories;

		public GameObject[] shopPrefabs;

		private Dictionary<string, AvatarBodyPartData> _bodyPartsLookup;

		private Dictionary<string, AvatarAccessoryData> _accessoriesLookup;

		private Dictionary<string, GameObject> _shopPrefabsLookup;

		public Dictionary<string, AvatarBodyPartData> bodyPartsLookup
		{
			get
			{
				if (_bodyPartsLookup == null)
				{
					_bodyPartsLookup = new Dictionary<string, AvatarBodyPartData>();
					foreach (AvatarBodyPartData bodyPart in bodyParts)
					{
						_bodyPartsLookup[bodyPart.name] = bodyPart;
					}
				}
				return _bodyPartsLookup;
			}
		}

		public Dictionary<string, AvatarAccessoryData> accessoriesLookup
		{
			get
			{
				if (_accessoriesLookup == null)
				{
					_accessoriesLookup = new Dictionary<string, AvatarAccessoryData>();
					foreach (AvatarAccessoryData accessory in accessories)
					{
						_accessoriesLookup[accessory.name] = accessory;
					}
				}
				return _accessoriesLookup;
			}
		}

		public Dictionary<string, GameObject> shopPrefabsLookup
		{
			get
			{
				if (_shopPrefabsLookup == null)
				{
					_shopPrefabsLookup = new Dictionary<string, GameObject>();
					foreach (GameObject shopPrefab in shopPrefabs)
					{
						_shopPrefabsLookup[shopPrefab.name] = shopPrefab;
					}
				}
				return _shopPrefabsLookup;
			}
		}
	}
}
