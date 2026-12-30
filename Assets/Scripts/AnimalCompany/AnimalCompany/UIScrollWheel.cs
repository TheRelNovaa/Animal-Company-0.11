using System.Linq;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR;
using System;
using UnityEngine;

namespace AnimalCompany
{
	public class UIScrollWheel : MonoBehaviour
	{
		public Func<float, bool> onScroll;

		public CollisionTrigger volumeTrigger;

		public Renderer meshRenderer;

		public Transform rotatingMesh;

		public Collider currentCollider;

		public Vector3 lastFramePosition;

		private float velocity;

		public float drag = 0.25f;

		private HandSide _handSide;

		public float degPerTick = 1f;

		public RandomSFX tickSound;

		public RandomSFX badTickSound;

		private float distCounter;

		private void Awake()
		{
			volumeTrigger.onTriggerEnter = (Action<Collider>)Delegate.Combine(volumeTrigger.onTriggerEnter, new Action<Collider>(TriggerEnter));
			volumeTrigger.onTriggerExit = (Action<Collider>)Delegate.Combine(volumeTrigger.onTriggerExit, new Action<Collider>(TriggerExit));
			meshRenderer.material.SetFloat("_Alpha", 0.5f);
		}

		private void FixedUpdate()
		{
			if (currentCollider != null)
			{
				Vector3 lastPosition = transform.InverseTransformPoint(lastFramePosition);
				Vector3 position = transform.InverseTransformPoint(currentCollider.transform.position);
				float angle = Vector2.SignedAngle(new Vector2(lastPosition.z, lastPosition.y), new Vector2(position.z, position.y));
				rotatingMesh.Rotate(Vector3.forward, angle, Space.Self);
				distCounter += angle;
				bool scrolled = onScroll != null && onScroll(angle);
				velocity = angle / Time.fixedDeltaTime;
				if (Mathf.Abs(distCounter) >= degPerTick)
				{
					distCounter = 0f;
					(scrolled ? tickSound : badTickSound).Play(transform.position, Mathf.Min(Mathf.Abs(velocity) / 30f, 1f) * 0.8f + 0.3f, SFXPlayMode.LocalOnly);
					XRInputManager.SendHapticImpulse(_handSide, 0.18f, 0.1f);
				}
				lastFramePosition = currentCollider.transform.position;
			}
			else
			{
				velocity *= 1f - Time.fixedDeltaTime * drag;
				if (velocity <= 0.01f && velocity >= -0.01f)
				{
					velocity = 0f;
					return;
				}
				rotatingMesh.Rotate(Vector3.forward, velocity * Time.fixedDeltaTime, Space.Self);
				bool scrolled = onScroll != null && onScroll(velocity * Time.fixedDeltaTime);
				distCounter += velocity * Time.fixedDeltaTime;
				if (Mathf.Abs(distCounter) >= degPerTick)
				{
					distCounter = 0f;
					(scrolled ? tickSound : badTickSound).Play(transform.position, Mathf.Min(Mathf.Abs(velocity) / 30f, 1f) * 0.8f + 0.3f, SFXPlayMode.LocalOnly);
				}
			}
		}

		private void TriggerEnter(Collider col)
		{
			if (col.gameObject.tag == "Hands")
			{
				_handSide = HandSide.Left;
				XRController controller = col.gameObject.GetComponentInParent<XRController>();
				bool isLeft = controller != null ? controller.controllerNode == XRNode.LeftHand : col.gameObject.name.EndsWith("_L");
				_handSide = isLeft ? HandSide.Left : HandSide.Right;
				XRInputManager.SendHapticImpulse(_handSide, 0.7f, 0.1f);
			}
			currentCollider = col;
			lastFramePosition = col.transform.position;
			meshRenderer.material.SetFloat("_Alpha", 1f);
		}

		private void TriggerExit(Collider col)
		{
			if (col == currentCollider)
			{
				XRInputManager.SendHapticImpulse(_handSide, 0.7f, 0.1f);
				currentCollider = null;
				meshRenderer.material.SetFloat("_Alpha", 0.35f);
			}
		}
	}
}
