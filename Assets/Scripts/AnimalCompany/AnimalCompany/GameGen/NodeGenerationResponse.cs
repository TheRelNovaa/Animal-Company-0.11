using System.Collections.Generic;
using UnityEngine;

namespace AnimalCompany.GameGen
{
	public struct NodeGenerationResponse
	{
		public bool success;

		public List<Socket> outerSockets;

		public List<Bounds> bounds;

		public NodeGenerationResult result;
	}
}
