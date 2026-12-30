using System;
using UnityEngine;

namespace AnimalCompany
{
	[CreateAssetMenu(fileName = "ItemData", menuName = "AnimalCompany/ItemData", order = 1)]
	public class ItemData : ScriptableObject
	{
		[Flags]
		public enum Type
		{
			None = 0,
			Unidentified = 1,
			Loot = 2,
			Purchasable = 4,
			Unique = 8
		}

		public string itemName;

		public int price;

		public int value;

		public Type type;

		public GameObject preview;

		public GameObject prefab;

		public bool isSellable => (type & Type.Unidentified) == 0;
	}
}
