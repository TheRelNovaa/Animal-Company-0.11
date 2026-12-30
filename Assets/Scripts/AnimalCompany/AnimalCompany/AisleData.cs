using System;
using UnityEngine;

namespace AnimalCompany
{
	[Serializable]
	public struct AisleData
	{
		public Vector3 center;

		public Vector3 direction;

		public Vector3[] endPoints;

		public Vector3[] stayPoints;

		public AisleData(Vector3 center, Vector3 direction, Vector3[] endPoints, float stayOffset)
		{
						this.center = center;
			this.direction = direction;
			this.endPoints = new Vector3[2];
			stayPoints = new Vector3[2];
			this.endPoints[0] = endPoints[0];
			Vector3 offset = (center - endPoints[0]).normalized * stayOffset;
			stayPoints = new Vector3[2]
			{
				endPoints[0] + offset,
				endPoints[1] - offset
			};
		}
	}
}
