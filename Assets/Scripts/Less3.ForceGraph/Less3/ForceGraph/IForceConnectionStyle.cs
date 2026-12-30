using UnityEngine;

namespace Less3.ForceGraph
{
	public interface IForceConnectionStyle
	{
		Color ConnectionColor { get; }

		bool Dashed { get; }
	}
}
