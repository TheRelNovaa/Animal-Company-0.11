using System.Collections.Generic;
using Fusion.XR.Host.Rig;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace Fusion.XR.Host.Locomotion
{
	public class RayBeamer : MonoBehaviour
	{
		public enum Status
		{
			NoBeam = 0,
			BeamNoHit = 1,
			BeamHit = 2
		}

		public HardwareHand hand;

		public bool useRayActionInput = true;

		public InputActionProperty rayAction;

		public Transform origin;

		public LayerMask targetLayerMask = ~0;

		public float maxDistance = 100f;

		[Header("Representation")]
		public LineRenderer lineRenderer;

		public float width = 0.02f;

		public Material lineMaterial;

		public Color hitColor = Color.green;

		public Color noHitColor = Color.red;

		public UnityEvent<Collider, Vector3> onRelease = new UnityEvent<Collider, Vector3>();

		public bool isRayEnabled;

		public Status status;

		public RayData ray;

		private Vector3 lastHit;

		private Collider lastHitCollider;

		public virtual void Awake()
		{
			if (lineRenderer == null)
			{
				lineRenderer = gameObject.AddComponent<LineRenderer>();
				lineRenderer.material = lineMaterial;
				lineRenderer.numCapVertices = 4;
			}
			lineRenderer.startWidth = width;
			lineRenderer.endWidth = width;
			lineRenderer.useWorldSpace = true;
			lineRenderer.enabled = false;
			if (origin == null)
			{
				origin = transform;
			}
			if (hand == null)
			{
				hand = GetComponentInParent<HardwareHand>();
			}
		}

		public virtual void Start()
		{
			rayAction.EnableWithDefaultXRBindings(hand.side, new List<string> { "thumbstickClicked", "primaryButton", "secondaryButton" });
		}

		public bool BeamCast(out RaycastHit hitInfo, Vector3 origin, Vector3 direction)
		{
			return Physics.Raycast(new Ray(origin, direction), out hitInfo, maxDistance, targetLayerMask);
		}

		public bool BeamCast(out RaycastHit hitInfo)
		{
			return BeamCast(out hitInfo, ray.origin, origin.forward);
		}

		public void Update()
		{
			if (useRayActionInput && rayAction.action != null)
			{
				isRayEnabled = rayAction.action.ReadValue<float>() == 1f;
			}
			ray.isRayEnabled = isRayEnabled;
			if (ray.isRayEnabled)
			{
				ray.origin = origin.position;
				if (BeamCast(out RaycastHit hit))
				{
					lastHitCollider = hit.collider;
					ray.target = hit.point;
					ray.color = hitColor;
					lastHit = hit.point;
					status = Status.BeamHit;
				}
				else
				{
					lastHitCollider = null;
					ray.target = ray.origin + origin.forward * maxDistance;
					ray.color = noHitColor;
					status = Status.BeamNoHit;
				}
			}
			else
			{
				if (status == Status.BeamHit)
				{
					onRelease?.Invoke(lastHitCollider, lastHit);
				}
				status = Status.NoBeam;
				lastHitCollider = null;
			}
			UpdateRay();
		}

		public void CancelHit()
		{
			status = Status.NoBeam;
		}

		private void UpdateRay()
		{
			lineRenderer.enabled = ray.isRayEnabled;
			if (ray.isRayEnabled)
			{
				lineRenderer.SetPositions(new Vector3[] { ray.origin, ray.target });
				lineRenderer.positionCount = 2;
				lineRenderer.startColor = ray.color;
				lineRenderer.endColor = ray.color;
			}
		}
	}
}
