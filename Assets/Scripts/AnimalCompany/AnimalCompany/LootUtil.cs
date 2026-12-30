using System.Collections.Generic;
using AnimalCompany.GameGen;

namespace AnimalCompany
{
	public static class LootUtil
	{
		public static Item PickRandomItem(List<WeightedItem> weightedItems, float totalItemWeight)
		{
			float value = UnityEngine.Random.Range(0f, totalItemWeight);
			foreach (WeightedItem weightedItem in weightedItems)
			{
				value -= weightedItem.weight;
				if (value <= 0f)
				{
					return weightedItem.item;
				}
			}
			return weightedItems[0].item;
		}
	}
}
