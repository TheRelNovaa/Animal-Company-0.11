using UnityEngine;

[AddComponentMenu("Dynamic Bone/Dynamic Bone Collider")]
public class DynamicBoneCollider : DynamicBoneColliderBase
{
	[Tooltip("The radius of the sphere or capsule.")]
	public float m_Radius = 0.5f;

	[Tooltip("The height of the capsule.")]
	public float m_Height;

	[Tooltip("The other radius of the capsule.")]
	public float m_Radius2;

	// The shape is a segment whose radius blends from _r0 at _a to _r1 at _b. A sphere has _a == _b.
	private Vector3 _a, _b;
	private float _r0, _r1;

	private void OnValidate()
	{
		m_Radius = Mathf.Max(m_Radius, 0f);
		m_Height = Mathf.Max(m_Height, 0f);
		m_Radius2 = Mathf.Max(m_Radius2, 0f);
	}

	public override void Prepare()
	{
		float scale = Mathf.Abs(transform.lossyScale.x);
		float r1 = m_Radius2 > 0f ? m_Radius2 : m_Radius;
		_r0 = m_Radius * scale;
		_r1 = r1 * scale;

		float half = m_Height * 0.5f;
		Vector3 axis = LocalAxis;
		_a = transform.TransformPoint(m_Center + axis * Mathf.Max(half - m_Radius, 0f));
		_b = transform.TransformPoint(m_Center - axis * Mathf.Max(half - r1, 0f));
	}

	public override bool Collide(ref Vector3 particlePosition, float particleRadius)
	{
		Vector3 ab = _b - _a;
		float len2 = ab.sqrMagnitude;
		float t = len2 > 0f ? Mathf.Clamp01(Vector3.Dot(particlePosition - _a, ab) / len2) : 0f;
		Vector3 closest = _a + ab * t;
		float radius = Mathf.Lerp(_r0, _r1, t);
		Vector3 d = particlePosition - closest;
		float dist = d.magnitude;

		if (m_Bound == Bound.Outside)
		{
			float limit = radius + particleRadius;
			if (dist >= limit || dist <= 0f)
				return false;
			particlePosition = closest + d * (limit / dist);
			return true;
		}

		float inner = Mathf.Max(radius - particleRadius, 0f);
		if (dist <= inner)
			return false;
		particlePosition = closest + d * (inner / dist);
		return true;
	}

	private void OnDrawGizmosSelected()
	{
		if (!enabled)
			return;
		Prepare();
		Gizmos.color = m_Bound == Bound.Outside ? Color.yellow : Color.magenta;
		Gizmos.DrawWireSphere(_a, _r0);
		if (_a != _b)
		{
			Gizmos.DrawWireSphere(_b, _r1);
			Gizmos.DrawLine(_a, _b);
		}
	}
}
