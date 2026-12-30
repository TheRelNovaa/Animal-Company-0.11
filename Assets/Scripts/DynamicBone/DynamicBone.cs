// Own replacement for the Dynamic Bone asset. Same fields and public members, new code:
// every bone is a Verlet particle that is pulled back towards its animated pose.
using System.Collections.Generic;
using UnityEngine;

[AddComponentMenu("Dynamic Bone/Dynamic Bone")]
public class DynamicBone : MonoBehaviour
{
	public enum UpdateMode { Normal = 0, AnimatePhysics = 1, UnscaledTime = 2, Default = 3 }

	public enum FreezeAxis { None = 0, X = 1, Y = 2, Z = 3 }

	private class Bone
	{
		public Transform transform;      // null for the virtual end bone
		public int parent;
		public int children;
		public float distance;           // along the chain from the root
		public float damping, elasticity, stiffness, inert, friction, radius;
		public bool collided;
		public Vector3 position, previous;
		public Vector3 localPosition;    // rest pose. For an end bone: offset from its parent
		public Quaternion localRotation;
	}

	private class Chain
	{
		public Transform root;
		public Vector3 localGravity;
		public float length;
		public readonly List<Bone> bones = new List<Bone>();
	}

	[Tooltip("The roots of the transform hierarchy to apply physics.")]
	public Transform m_Root;

	public List<Transform> m_Roots;

	[Tooltip("Internal physics simulation rate.")]
	public float m_UpdateRate = 60f;

	public UpdateMode m_UpdateMode = UpdateMode.Default;

	[Range(0f, 1f)]
	[Tooltip("How much the bones slowed down.")]
	public float m_Damping = 0.1f;

	public AnimationCurve m_DampingDistrib;

	[Tooltip("How much the force applied to return each bone to original orientation.")]
	[Range(0f, 1f)]
	public float m_Elasticity = 0.1f;

	public AnimationCurve m_ElasticityDistrib;

	[Tooltip("How much bone's original orientation are preserved.")]
	[Range(0f, 1f)]
	public float m_Stiffness = 0.1f;

	public AnimationCurve m_StiffnessDistrib;

	[Range(0f, 1f)]
	[Tooltip("How much character's position change is ignored in physics simulation.")]
	public float m_Inert;

	public AnimationCurve m_InertDistrib;

	[Tooltip("How much the bones slowed down when collide.")]
	public float m_Friction;

	public AnimationCurve m_FrictionDistrib;

	[Tooltip("Each bone can be a sphere to collide with colliders. Radius describe sphere's size.")]
	public float m_Radius;

	public AnimationCurve m_RadiusDistrib;

	[Tooltip("If End Length is not zero, an extra bone is generated at the end of transform hierarchy.")]
	public float m_EndLength;

	[Tooltip("If End Offset is not zero, an extra bone is generated at the end of transform hierarchy.")]
	public Vector3 m_EndOffset = Vector3.zero;

	[Tooltip("The force apply to bones. Partial force apply to character's initial pose is cancelled out.")]
	public Vector3 m_Gravity = Vector3.zero;

	[Tooltip("The force apply to bones.")]
	public Vector3 m_Force = Vector3.zero;

	[Range(0f, 1f)]
	[Tooltip("Control how physics blends with existing animation.")]
	public float m_BlendWeight = 1f;

	[Tooltip("Collider objects interact with the bones.")]
	public List<DynamicBoneColliderBase> m_Colliders;

	[Tooltip("Bones exclude from physics simulation.")]
	public List<Transform> m_Exclusions;

	[Tooltip("Constrain bones to move on specified plane.")]
	public FreezeAxis m_FreezeAxis = FreezeAxis.None;

	[Tooltip("Disable physics simulation automatically if character is far from camera or player.")]
	public bool m_DistantDisable;

	public Transform m_ReferenceObject;

	public float m_DistanceToObject = 20f;

	[HideInInspector]
	public bool m_Multithread = true;    // kept for old scenes, this version runs on the main thread

	private const int MaxStepsPerFrame = 3;

	private readonly List<Chain> _chains = new List<Chain>();
	private readonly List<DynamicBoneColliderBase> _active = new List<DynamicBoneColliderBase>();
	private Vector3 _lastOrigin, _moved;
	private float _scale = 1f, _time;
	private bool _tooFar;

	private void Start() => SetupParticles();

	private void OnEnable() => ResetPositions();

	private void OnDisable() => RestorePose();

	private void OnValidate()
	{
		m_UpdateRate = Mathf.Max(m_UpdateRate, 0f);
		m_Damping = Mathf.Clamp01(m_Damping);
		m_Elasticity = Mathf.Clamp01(m_Elasticity);
		m_Stiffness = Mathf.Clamp01(m_Stiffness);
		m_Inert = Mathf.Clamp01(m_Inert);
		m_Friction = Mathf.Clamp01(m_Friction);
		m_Radius = Mathf.Max(m_Radius, 0f);
		if (Application.isPlaying && _chains.Count > 0)
			UpdateParameters();
	}

	// The rest pose goes back before animation runs, so bones without animation don't drift.
	private void FixedUpdate()
	{
		if (m_UpdateMode == UpdateMode.AnimatePhysics && Running)
			RestorePose();
	}

	private void Update()
	{
		if (m_UpdateMode != UpdateMode.AnimatePhysics && Running)
			RestorePose();
	}

	private void LateUpdate()
	{
		if (_chains.Count == 0)
			return;
		CheckDistance();
		if (Running)
			Simulate(m_UpdateMode == UpdateMode.UnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime);
	}

	private bool Running => m_BlendWeight > 0f && !_tooFar;

	public void SetWeight(float w)
	{
		if (m_BlendWeight == w)
			return;
		if (w == 0f)
			RestorePose();
		else if (m_BlendWeight == 0f)
			ResetPositions();
		m_BlendWeight = w;
	}

	public float GetWeight() => m_BlendWeight;

	/// <summary>Rebuilds the simulated bones. Call it after changing the roots or the hierarchy.</summary>
	public void SetupParticles()
	{
		_chains.Clear();
		AddChain(m_Root);
		if (m_Roots != null)
			foreach (Transform r in m_Roots)
				AddChain(r);
		_scale = Mathf.Abs(transform.lossyScale.x);
		_lastOrigin = transform.position;
		_moved = Vector3.zero;
		_time = 0f;
		UpdateParameters();
	}

	/// <summary>Applies changed settings and distribution curves to the existing bones.</summary>
	public void UpdateParameters()
	{
		foreach (Chain c in _chains)
		{
			c.localGravity = c.root.InverseTransformDirection(m_Gravity.normalized) * m_Gravity.magnitude;
			foreach (Bone b in c.bones)
			{
				float at = c.length > 0f ? b.distance / c.length : 0f;
				b.damping = Mathf.Clamp01(m_Damping * Along(m_DampingDistrib, at));
				b.elasticity = Mathf.Clamp01(m_Elasticity * Along(m_ElasticityDistrib, at));
				b.stiffness = Mathf.Clamp01(m_Stiffness * Along(m_StiffnessDistrib, at));
				b.inert = Mathf.Clamp01(m_Inert * Along(m_InertDistrib, at));
				b.friction = Mathf.Clamp01(m_Friction * Along(m_FrictionDistrib, at));
				b.radius = Mathf.Max(m_Radius * Along(m_RadiusDistrib, at), 0f);
			}
		}
	}

	private static float Along(AnimationCurve curve, float t) => curve != null && curve.length > 0 ? curve.Evaluate(t) : 1f;

	private void AddChain(Transform root)
	{
		if (root == null || _chains.Exists(x => x.root == root))
			return;
		var chain = new Chain { root = root };
		AddBone(chain, root, -1, 0f);
		_chains.Add(chain);
	}

	private void AddBone(Chain chain, Transform t, int parent, float distance)
	{
		var bone = new Bone { transform = t, parent = parent, position = t.position, previous = t.position, localPosition = t.localPosition, localRotation = t.localRotation };
		if (parent >= 0)
			distance += Link(chain, bone, parent);
		int index = Register(chain, bone, distance);

		bool hasChild = false;
		for (int i = 0; i < t.childCount; i++)
		{
			Transform child = t.GetChild(i);
			if (m_Exclusions != null && m_Exclusions.Contains(child))
				continue;
			hasChild = true;
			AddBone(chain, child, index, distance);
		}
		if (hasChild || (m_EndLength <= 0f && m_EndOffset == Vector3.zero))
			return;

		// virtual bone, so that the last real one can rotate
		Vector3 offset;
		if (m_EndLength > 0f)
			offset = t.parent != null ? t.InverseTransformPoint(t.position + (t.position - t.parent.position) * m_EndLength) : new Vector3(m_EndLength, 0f, 0f);
		else
			offset = t.InverseTransformPoint(transform.TransformDirection(m_EndOffset) + t.position);
		Vector3 p = t.TransformPoint(offset);
		var end = new Bone { parent = index, position = p, previous = p, localPosition = offset, localRotation = Quaternion.identity };
		Register(chain, end, distance + Link(chain, end, index));
	}

	private static float Link(Chain chain, Bone bone, int parent)
	{
		chain.bones[parent].children++;
		return Vector3.Distance(chain.bones[parent].position, bone.position);
	}

	private static int Register(Chain chain, Bone bone, float distance)
	{
		bone.distance = distance;
		chain.length = Mathf.Max(chain.length, distance);
		chain.bones.Add(bone);
		return chain.bones.Count - 1;
	}

	private void CheckDistance()
	{
		if (!m_DistantDisable)
		{
			_tooFar = false;
			return;
		}
		Transform target = m_ReferenceObject;
		if (target == null && Camera.main != null)
			target = Camera.main.transform;
		if (target == null)
			return;
		bool far = (target.position - transform.position).sqrMagnitude > m_DistanceToObject * m_DistanceToObject;
		if (far == _tooFar)
			return;
		if (far)
			RestorePose();
		else
			ResetPositions();
		_tooFar = far;
	}

	private void RestorePose()
	{
		foreach (Chain c in _chains)
			foreach (Bone b in c.bones)
				if (b.transform != null)
				{
					if (b.parent >= 0)     // the root is placed by its owner
						b.transform.localPosition = b.localPosition;
					b.transform.localRotation = b.localRotation;
				}
	}

	private void ResetPositions()
	{
		foreach (Chain c in _chains)
			foreach (Bone b in c.bones)
			{
				b.position = b.previous = Target(c, b);
				b.collided = false;
			}
		_lastOrigin = transform.position;
		_moved = Vector3.zero;
		_time = 0f;
	}

	// Where the animated pose puts a bone right now.
	private static Vector3 Target(Chain c, Bone b)
	{
		if (b.transform != null)
			return b.transform.position;
		Transform p = c.bones[b.parent].transform;
		return p != null ? p.TransformPoint(b.localPosition) : b.position;
	}

	private void Simulate(float dt)
	{
		_scale = Mathf.Abs(transform.lossyScale.x);
		_moved += transform.position - _lastOrigin;
		_lastOrigin = transform.position;

		_active.Clear();
		if (m_Colliders != null)
			foreach (DynamicBoneColliderBase c in m_Colliders)
				if (c != null && c.isActiveAndEnabled)
				{
					if (c.PrepareFrame != Time.frameCount)
					{
						c.Prepare();
						c.PrepareFrame = Time.frameCount;
					}
					_active.Add(c);
				}

		int steps = 1;
		float step = dt * 60f;       // the settings are tuned for 60 steps a second
		if (m_UpdateMode != UpdateMode.Default && m_UpdateRate > 0f)
		{
			float length = 1f / m_UpdateRate;
			step = 1f;
			_time += dt;
			steps = Mathf.FloorToInt(_time / length);
			_time -= steps * length;
			steps = Mathf.Min(steps, MaxStepsPerFrame);
		}

		if (steps == 0)
		{
			// no step this frame: follow the object so the bones don't lag behind it
			foreach (Chain c in _chains)
				Follow(c);
			_moved = Vector3.zero;
		}
		for (int i = 0; i < steps; i++)
		{
			foreach (Chain c in _chains)
			{
				Integrate(c, step);
				Constrain(c, step);
			}
			_moved = Vector3.zero;   // the object's own movement counts once
		}
		foreach (Chain c in _chains)
			Apply(c);
	}

	private void Follow(Chain c)
	{
		foreach (Bone b in c.bones)
			if (b.parent < 0)
			{
				b.previous = b.position;
				b.position = b.transform != null ? b.transform.position : b.position;
			}
			else
			{
				b.position += _moved;
				b.previous += _moved;
				KeepLength(c, b);
			}
	}

	private void Integrate(Chain c, float step)
	{
		// only the part of gravity that the rest pose doesn't already contain
		Vector3 gravityDir = m_Gravity.normalized;
		Vector3 rest = c.root != null ? c.root.TransformDirection(c.localGravity) : Vector3.zero;
		Vector3 gravity = m_Gravity - gravityDir * Mathf.Max(Vector3.Dot(rest, gravityDir), 0f);
		Vector3 force = (gravity + m_Force) * (_scale * step);

		foreach (Bone b in c.bones)
		{
			if (b.parent < 0)
			{
				b.previous = b.position;
				if (b.transform != null)
					b.position = b.transform.position;
				continue;
			}
			Vector3 velocity = b.position - b.previous;
			Vector3 carried = _moved * b.inert;
			float damping = b.collided ? Mathf.Clamp01(b.damping + b.friction) : b.damping;
			b.collided = false;
			b.previous = b.position + carried;
			b.position += velocity * (1f - damping) + force + carried;
		}
	}

	private void Constrain(Chain c, float step)
	{
		for (int i = 1; i < c.bones.Count; i++)
		{
			Bone b = c.bones[i];
			Bone p = c.bones[b.parent];
			Vector3 pose = p.position + (Target(c, b) - Target(c, p));
			float length = Vector3.Distance(pose, p.position);

			// pull towards the pose, then stop it from straying further than stiffness allows
			b.position += (pose - b.position) * Mathf.Clamp01(b.elasticity * step);
			if (b.stiffness > 0f)
			{
				Vector3 off = pose - b.position;
				float dist = off.magnitude, max = length * (1f - b.stiffness) * 2f;
				if (dist > max && dist > 0f)
					b.position += off * ((dist - max) / dist);
			}

			foreach (DynamicBoneColliderBase col in _active)
				b.collided |= col.Collide(ref b.position, b.radius * _scale);

			if (m_FreezeAxis != FreezeAxis.None && p.transform != null)
			{
				Vector3 n = m_FreezeAxis == FreezeAxis.X ? p.transform.right : m_FreezeAxis == FreezeAxis.Y ? p.transform.up : p.transform.forward;
				b.position -= n * Vector3.Dot(b.position - p.position, n);
			}
			KeepLength(c, b);
		}
	}

	private static void KeepLength(Chain c, Bone b)
	{
		Bone p = c.bones[b.parent];
		Vector3 d = b.position - p.position;
		float dist = d.magnitude;
		if (dist > 0f)
			b.position = p.position + d * (Vector3.Distance(Target(c, b), Target(c, p)) / dist);
	}

	// Turns each parent so that it points at its child, then moves the child.
	private void Apply(Chain c)
	{
		for (int i = 1; i < c.bones.Count; i++)
		{
			Bone b = c.bones[i];
			Bone p = c.bones[b.parent];
			Vector3 position = b.position;
			if (m_BlendWeight < 1f)
				position = Vector3.Lerp(Target(c, b), position, m_BlendWeight);
			if (p.transform != null && p.children == 1)
			{
				Vector3 from = Target(c, b) - p.transform.position;
				Vector3 to = position - p.transform.position;
				p.transform.rotation = Quaternion.FromToRotation(from, to) * p.transform.rotation;
			}
			if (b.transform != null)
				b.transform.position = position;
		}
	}

	private void OnDrawGizmosSelected()
	{
		if (!enabled)
			return;
		if (!Application.isPlaying)
			SetupParticles();
		Gizmos.color = Color.white;
		foreach (Chain c in _chains)
			foreach (Bone b in c.bones)
			{
				if (b.parent >= 0)
					Gizmos.DrawLine(b.position, c.bones[b.parent].position);
				if (b.radius > 0f)
					Gizmos.DrawWireSphere(b.position, b.radius * _scale);
			}
	}
}
