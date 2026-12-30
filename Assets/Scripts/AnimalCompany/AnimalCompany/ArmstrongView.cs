using UnityEngine;

namespace AnimalCompany
{
	public class ArmstrongView : MobView
	{
		private bool _isHeadMoving = true;

		private float _headMovingSpeed = 0.2f;

		private Vector3 _headLookAtLocalPositionCached;

		protected override void Awake()
		{
			base.Awake();
			_headLookAtLocalPositionCached = _headLookAt.localPosition;
		}

		protected override void Update()
		{
			base.Update();
			if (_isHeadMoving)
			{
				_headLookAt.localPosition = new Vector3(Mathf.Sin(Time.time * _headMovingSpeed), _headLookAtLocalPositionCached.y, _headLookAtLocalPositionCached.z);
			}
		}

		public void SetHeadMoving(bool isHeadMoving, float speed = 0.2f)
		{
			_isHeadMoving = isHeadMoving;
			_headMovingSpeed = speed;
			if (!isHeadMoving)
			{
				_headLookAt.localPosition = _headLookAtLocalPositionCached;
			}
		}

		public void SetHeadLookAtTarget(Vector3 target, Vector3 viewPoint)
		{
			_headLookAt.position = _head.position + (target - viewPoint).normalized;
		}
	}
}
