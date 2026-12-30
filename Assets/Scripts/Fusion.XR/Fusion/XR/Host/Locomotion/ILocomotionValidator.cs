using UnityEngine;

namespace Fusion.XR.Host.Locomotion
{
	public interface ILocomotionValidator
	{
		bool CanMoveHeadset(Vector3 headserNewPosition);
	}
}
