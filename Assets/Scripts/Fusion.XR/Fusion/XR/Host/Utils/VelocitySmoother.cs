using Fusion;
using Debug = UnityEngine.Debug;
using UnityEngine;

namespace Fusion.XR.Host.Utils
{
	public class VelocitySmoother : MonoBehaviour
	{
		[Tooltip("If false, the velocity won't be computed anymore - to decrease CPU usage")]
		public bool istrackingVelocity = true;

		[Tooltip("If true (and a rigidbody is present), the returned average velocity will preserve the direction of the rigidbody velocity")]
		public bool useRigidbodyVelocityDirection = true;

		private Rigidbody rb;

		private NetworkObject no;

		private const int velocityBufferSize = 5;

		private Vector3 lastPosition;

		private Quaternion previousRotation;

		private Vector3[] lastMoves = new Vector3[velocityBufferSize];

		private Vector3[] lastAngularVelocities = new Vector3[velocityBufferSize];

		private float[] lastDeltaTime = new float[velocityBufferSize];

		private int lastMoveIndex;

		public Vector3 AverageVelocity
		{
			get
			{
				Vector3 move = Vector3.zero;
				float time = 0f;
				for (int i = 0; i < velocityBufferSize; i++)
				{
					if (lastDeltaTime[i] != 0f)
					{
						move += lastMoves[i];
						time += lastDeltaTime[i];
					}
				}
				if (time == 0f)
				{
					return Vector3.zero;
				}
				Vector3 velocity = move / time;
				if (rb && useRigidbodyVelocityDirection)
				{
					velocity = velocity.magnitude * rb.velocity.normalized;
				}
				return velocity;
			}
		}

		public Vector3 AverageAngularVelocity
		{
			get
			{
				Vector3 angularVelocity = Vector3.zero;
				int count = 0;
				for (int i = 0; i < velocityBufferSize; i++)
				{
					if (lastDeltaTime[i] != 0f)
					{
						angularVelocity += lastAngularVelocities[i];
						count++;
					}
				}
				return count == 0 ? Vector3.zero : angularVelocity / count;
			}
		}

		private void Awake()
		{
			rb = GetComponent<Rigidbody>();
			no = GetComponentInParent<NetworkObject>();
		}

		private void TrackVelocity()
		{
			lastMoves[lastMoveIndex] = transform.position - lastPosition;
			lastAngularVelocities[lastMoveIndex] = previousRotation.AngularVelocityChange(transform.rotation, Time.deltaTime);
			lastDeltaTime[lastMoveIndex] = Time.deltaTime;
			lastMoveIndex = (lastMoveIndex + 1) % velocityBufferSize;
			lastPosition = transform.position;
			previousRotation = transform.rotation;
		}

		public void ResetVelocityTracking()
		{
			for (int i = 0; i < velocityBufferSize; i++)
			{
				lastDeltaTime[i] = 0f;
			}
			lastMoveIndex = 0;
		}

		private void Update()
		{
			if (no && no.Runner && no.Runner.IsResimulation)
			{
				return;
			}
			if (istrackingVelocity)
			{
				TrackVelocity();
			}
		}
	}
}
