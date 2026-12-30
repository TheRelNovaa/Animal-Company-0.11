using UnityEngine;

namespace Fusion.XR.Host.Rig
{
	public interface IHandRepresentation
	{
		GameObject gameObject { get; }

		bool IsMeshDisplayed { get; }

		Material SharedHandMaterial { get; }

		void SetHandCommand(HandCommand command);

		void SetHandColor(Color color);

		void SetHandMaterial(Material material);

		void DisplayMesh(bool shouldDisplay);
	}
}
