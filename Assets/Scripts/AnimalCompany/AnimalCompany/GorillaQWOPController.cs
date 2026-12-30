using UnityEngine;

namespace AnimalCompany
{
	public class GorillaQWOPController : MonoBehaviour
	{
		[SerializeField]
		private Transform _headTransform;

		[SerializeField]
		private Transform _rightHandTransform;

		[SerializeField]
		private Transform _leftHandTransform;

		[SerializeField]
		private float _lerpSpeed;

		private Vector3 _targetLeftHandPosition;

		private Vector3 _targetRightHandPosition;

		private void Update()
		{
			Vector3 leftHand = _targetLeftHandPosition;
			if (Input.GetKey(KeyCode.W))
			{
				leftHand = Vector3.left * 0.25f + Vector3.forward;
			}
			else if (Input.GetKey(KeyCode.Q))
			{
				leftHand = Vector3.left * 0.25f + Vector3.down;
			}
			_targetLeftHandPosition = Vector3.Lerp(_targetLeftHandPosition, leftHand, _lerpSpeed * Time.deltaTime);
			_leftHandTransform.position = _headTransform.localToWorldMatrix.MultiplyPoint(_targetLeftHandPosition);
			Vector3 rightHand = _targetRightHandPosition;
			if (Input.GetKey(KeyCode.O))
			{
				rightHand = Vector3.right * 0.25f + Vector3.forward;
			}
			else if (Input.GetKey(KeyCode.P))
			{
				rightHand = Vector3.right * 0.25f + Vector3.down;
			}
			_targetRightHandPosition = Vector3.Lerp(_targetRightHandPosition, rightHand, _lerpSpeed * Time.deltaTime);
			_rightHandTransform.position = _headTransform.localToWorldMatrix.MultiplyPoint(_targetRightHandPosition);
		}
	}
}
