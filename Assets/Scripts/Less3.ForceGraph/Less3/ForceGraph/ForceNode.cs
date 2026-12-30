using UnityEngine;

namespace Less3.ForceGraph
{
	public abstract class ForceNode : ScriptableObject
	{
		public Vector2 position;

		public override string ToString()
		{
			return name;
		}
	}
}
