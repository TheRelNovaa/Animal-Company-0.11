using System;
using UnityEngine;

namespace AnimalCompany.AvatarSystem
{
	[Serializable]
	public class GarmentRefitPreProcessResult
	{
		public Vector3[] verticesCageSpace;

		public Vector3[] closestCagePoints;

		public Vector3[] displacementVectors;

		public int[] closestCageTriangle;
	}
}
