using System.Collections.Generic;
using UnityEngine;

namespace AnimalCompany.GameGen
{
	public class NodeGenerationResult
	{
		public Archetype archetype;

		public GameObject parentObject;

		public List<Tile> tiles = new List<Tile>();

		public List<NavPoint> navPoints = new List<NavPoint>();

		public List<ItemPoint> itemPoints = new List<ItemPoint>();

		public NavZone navZone;
	}
}
