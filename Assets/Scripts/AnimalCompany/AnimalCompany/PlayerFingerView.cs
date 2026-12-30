using UnityEngine;

namespace AnimalCompany
{
	public class PlayerFingerView : MonoBehaviour
	{
		[Header("Smoothing")]
		public bool smoothingValues;

		private float _targetThumbValue;

		private float _targetIndexValue;

		private float _targetMiddleValue;

		private float _thumbValue;

		private float _indexValue;

		private float _middleValue;

		private bool _isSmoothingThumb;

		private bool _isSmoothingIndex;

		private bool _isSmoothingMiddle;

		[Header("Bones")]
		[SerializeField]
		private Transform[] _thumbBones;

		[SerializeField]
		private Transform[] _indexBones;

		[SerializeField]
		private Transform[] _middleBones;

		[SerializeField]
		private Transform[] _ringBones;

		[SerializeField]
		private Transform[] _pinkyBones;

		[Header("Reference to copy values")]
		[SerializeField]
		private PlayerFingerView _fingerViewOtherSide;

		[Header("Store values")]
		public float[] _thumbStretchValues;

		public float[] _indexStretchValues;

		public float[] _middleStretchValues;

		public float[] _ringStretchValues;

		public float[] _pinkyStretchValues;

		public float[] _thumbBentValues;

		public float[] _indexBentValues;

		public float[] _middleBentValues;

		public float[] _ringBentValues;

		public float[] _pinkyBentValues;

		[Header("Debug")]
		[SerializeField]
		private bool _testInEditor;

		[SerializeField]
		[Range(0f, 1f)]
		private float _thumbValueDebug;

		[SerializeField]
		[Range(0f, 1f)]
		private float _indexValueDebug;

		[SerializeField]
		[Range(0f, 1f)]
		private float _middleValueDebug;

		private float _smoothingSpeed => smoothingValues ? 25f : 35f;

		private void Update()
		{
			if (_isSmoothingThumb)
			{
				_thumbValue = Mathf.Lerp(_thumbValue, _targetThumbValue, Time.deltaTime * _smoothingSpeed);
				if (Mathf.Abs(_thumbValue - _targetThumbValue) < 0.005f)
				{
					_thumbValue = _targetThumbValue;
					_isSmoothingThumb = false;
				}
				ApplyThumbValues(_thumbValue);
			}
			if (smoothingValues)
			{
				if (_isSmoothingIndex)
				{
					_indexValue = Mathf.Lerp(_indexValue, _targetIndexValue, Time.deltaTime * _smoothingSpeed);
					if (Mathf.Abs(_indexValue - _targetIndexValue) < 0.005f)
					{
						_indexValue = _targetIndexValue;
						_isSmoothingIndex = false;
					}
					ApplyIndexValues(_indexValue);
				}
				if (_isSmoothingMiddle)
				{
					_middleValue = Mathf.Lerp(_middleValue, _targetMiddleValue, Time.deltaTime * _smoothingSpeed);
					if (Mathf.Abs(_middleValue - _targetMiddleValue) < 0.005f)
					{
						_middleValue = _targetMiddleValue;
						_isSmoothingMiddle = false;
					}
					ApplyMiddleValues(_middleValue);
				}
			}
		}

		public void SetThumbValues(float value)
		{
			_isSmoothingThumb = true;
			_targetThumbValue = value;
			if (!Application.isPlaying)
			{
				ApplyThumbValues(value);
			}
		}

		private void ApplyThumbValues(float value)
		{
			for (int i = 0; i < _thumbBones.Length; i++)
			{
				_thumbBones[i].localEulerAngles = new Vector3(_thumbBones[i].localEulerAngles.x, _thumbBones[i].localEulerAngles.y, GetInterpolatedValue(_thumbStretchValues[i], _thumbBentValues[i], value));
			}
		}

		public void SetIndexValues(float value)
		{
			if (smoothingValues)
			{
				_isSmoothingIndex = true;
				_targetIndexValue = value;
			}
			else
			{
				ApplyIndexValues(value);
			}
		}

		private void ApplyIndexValues(float value)
		{
			for (int i = 0; i < _indexBones.Length; i++)
			{
				_indexBones[i].localEulerAngles = new Vector3(_indexBones[i].localEulerAngles.x, _indexBones[i].localEulerAngles.y, GetInterpolatedValue(_indexStretchValues[i], _indexBentValues[i], value));
			}
		}

		public void SetMiddleValues(float value)
		{
			if (smoothingValues)
			{
				_isSmoothingMiddle = true;
				_targetMiddleValue = value;
			}
			else
			{
				ApplyMiddleValues(value);
			}
		}

		private void ApplyMiddleValues(float value)
		{
			if (_middleBones != null)
			{
				for (int i = 0; i < _middleBones.Length; i++)
				{
					if (_middleBones[i] != null)
					{
						_middleBones[i].localEulerAngles = new Vector3(_middleBones[i].localEulerAngles.x, _middleBones[i].localEulerAngles.y, GetInterpolatedValue(_middleStretchValues[i], _middleBentValues[i], value));
					}
				}
			}
			if (_ringBones != null)
			{
				for (int i = 0; i < _ringBones.Length; i++)
				{
					if (_ringBones[i] != null)
					{
						_ringBones[i].localEulerAngles = new Vector3(_ringBones[i].localEulerAngles.x, _ringBones[i].localEulerAngles.y, GetInterpolatedValue(_ringStretchValues[i], _ringBentValues[i], value));
					}
				}
			}
			if (_pinkyBones != null)
			{
				for (int i = 0; i < _pinkyBones.Length; i++)
				{
					if (_pinkyBones[i] != null)
					{
						_pinkyBones[i].localEulerAngles = new Vector3(_pinkyBones[i].localEulerAngles.x, _pinkyBones[i].localEulerAngles.y, GetInterpolatedValue(_pinkyStretchValues[i], _pinkyBentValues[i], value));
					}
				}
			}
		}

		private float GetInterpolatedValue(float stretch, float bent, float value)
		{
			float wrappedStretch = stretch;
			float wrappedBent = bent;
			if (stretch > bent)
			{
				wrappedStretch -= 360f;
			}
			else
			{
				wrappedBent -= 360f;
			}
			if (Mathf.Abs(wrappedStretch - wrappedBent) <= Mathf.Abs(stretch - bent))
			{
				stretch = wrappedStretch;
				bent = wrappedBent;
			}
			return Mathf.Lerp(stretch, bent, value);
		}
	}
}
