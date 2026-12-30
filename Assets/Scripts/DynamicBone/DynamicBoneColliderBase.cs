// Own replacement for the Dynamic Bone asset. Same fields and public members, new code.
using UnityEngine;

public class DynamicBoneColliderBase : MonoBehaviour
{
	public enum Direction { X = 0, Y = 1, Z = 2 }

	public enum Bound { Outside = 0, Inside = 1 }

	[Tooltip("The axis of the capsule's height.")]
	public Direction m_Direction = Direction.Y;

	[Tooltip("The center of the sphere or capsule, in the object's local space.")]
	public Vector3 m_Center = Vector3.zero;

	[Tooltip("Constrain bones to outside bound or inside bound.")]
	public Bound m_Bound = Bound.Outside;

	public int PrepareFrame { get; set; }

	public virtual void Start() { }

	/// <summary>Caches world space data. Called once per frame before any Collide call.</summary>
	public virtual void Prepare() { }

	/// <summary>Pushes a particle out of (or back into) the shape. Returns true when it was moved.</summary>
	public virtual bool Collide(ref Vector3 particlePosition, float particleRadius) => false;

	protected Vector3 LocalAxis => m_Direction == Direction.X ? Vector3.right : m_Direction == Direction.Y ? Vector3.up : Vector3.forward;
}
