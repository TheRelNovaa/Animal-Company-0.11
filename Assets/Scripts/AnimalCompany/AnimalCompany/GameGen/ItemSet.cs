using System.Collections.Generic;
using UnityEngine;

namespace AnimalCompany.GameGen
{
	[CreateAssetMenu(fileName = "ItemSet", menuName = "GameGen/Item Set", order = 0)]
	public class ItemSet : ScriptableObject
	{
		public List<WeightedItem> items = new List<WeightedItem> { new WeightedItem { weight = 1f } };
	}
}
