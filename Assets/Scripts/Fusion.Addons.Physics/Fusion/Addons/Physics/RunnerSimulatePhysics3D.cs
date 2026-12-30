using UnityEngine;

namespace Fusion.Addons.Physics
{
	/// <summary>
	/// Not needed any more: Unity runs the physics in FixedUpdate and Fusion 2.1 syncs the result.
	/// Kept so the runner prefab doesn't lose a component.
	/// </summary>
	[DisallowMultipleComponent]
	public class RunnerSimulatePhysics3D : SimulationBehaviour
	{
	}
}
