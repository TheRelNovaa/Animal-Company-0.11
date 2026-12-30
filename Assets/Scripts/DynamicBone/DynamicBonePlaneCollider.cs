using UnityEngine;

[AddComponentMenu("Dynamic Bone/Dynamic Bone Plane Collider")]
public class DynamicBonePlaneCollider : DynamicBoneColliderBase
{
	private Plane m_Plane;

	public override void Prepare()
	{
		m_Plane = new Plane(transform.TransformDirection(LocalAxis), transform.TransformPoint(m_Center));
	}

	public override bool Collide(ref Vector3 particlePosition, float particleRadius)
	{
		float side = m_Bound == Bound.Outside ? 1f : -1f;
		float depth = side * m_Plane.GetDistanceToPoint(particlePosition);
		if (depth >= 0f)
			return false;
		particlePosition -= m_Plane.normal * (side * depth);
		return true;
	}

	private void OnDrawGizmosSelected()
	{
		if (!enabled)
			return;
		Prepare();
		Gizmos.color = m_Bound == Bound.Outside ? Color.yellow : Color.magenta;
		Vector3 p = transform.TransformPoint(m_Center);
		Gizmos.DrawLine(p, p + m_Plane.normal);
	}
}
