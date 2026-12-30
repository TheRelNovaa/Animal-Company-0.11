using AnimalCompany.GorillaLocomotion;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SpatialTracking;
using UnityEngine.XR.Interaction.Toolkit;

namespace AnimalCompany
{
	public class PlayerEditorController : MonoBehaviour
	{
		public bool useEditorController = true;

		[SerializeField]
		private RandomSFX footstepSFX;

		private float _footStepDistance = 0.65f;

		private float _footStepDistAccum;

		private Vector3 _prevPosition;

		[SerializeField]
		private Player _player;

		[SerializeField]
		private Rigidbody _playerRigidbody;

		[SerializeField]
		private XRController _xrControllerLeft;

		[SerializeField]
		private XRController _xrControllerRight;

		[SerializeField]
		private TrackedPoseDriver _trackedPoseDriverHead;

		public InputAction playerControl;

		public InputAction inputActionDash;

		public InputAction inputActionJump;

		public InputAction inputActionMouseInput;

		public InputAction inputActionMouseClick;

		private InputAction _inputActionTestKey1;

		private InputAction _inputActionTestKey2;

		private InputAction _inputActionTestKey3;

		public static bool isEditorController;

		public static Transform editorControllerTransform;

		public AudioSource windAudioSource;

		public Vector2 windSpeedRange = new Vector2(0.5f, 1.5f);

		private Rigidbody _rigidbody;

		private float movementSpeed = 6f;

		private float fastMovementSpeed = 10f;

		public float freeLookSensitivity = 5f;

		public float zoomSensitivity = 10f;

		public float fastZoomSensitivity = 50f;

		private bool looking;

		private bool _isFastMode;

		private void Awake()
		{
			isEditorController = false;
		}
	}
}
