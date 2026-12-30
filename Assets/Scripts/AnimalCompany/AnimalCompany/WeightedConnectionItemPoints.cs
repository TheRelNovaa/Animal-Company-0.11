using System;
using System.Collections.Generic;
using AnimalCompany.GameGen;

namespace AnimalCompany
{
	[Serializable]
	public class WeightedConnectionItemPoints
	{
		public int connectionWeight;

		public List<ItemPoint> itemPoints;
	}
}
