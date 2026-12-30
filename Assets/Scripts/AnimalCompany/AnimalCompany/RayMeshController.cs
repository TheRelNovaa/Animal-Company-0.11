using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace AnimalCompany
{
	public class RayMeshController : MonoBehaviour
	{
		private static readonly int PROP_DURATION = Shader.PropertyToID("_Duration");

		private static readonly int PROP_DISTANCE = Shader.PropertyToID("_Distance");

		private static readonly int PROP_START_TIME = Shader.PropertyToID("_StartTime");

		[SerializeField]
		private Mesh _rayMesh;

		[SerializeField]
		private Material _rayMaterial;

		[SerializeField]
		private float _duration;

		private IEnumerator _playCoroutine;

		private Matrix4x4[] _rayMatrices;

		public void Play(Transform tip, List<Vector3> rayDirections, float shootSpread = 0.07f, float rayDistance = 20f)
		{
			_rayMaterial.SetFloat(PROP_DURATION, _duration);
			_rayMaterial.SetFloat(PROP_DISTANCE, rayDistance);
			_rayMaterial.SetFloat(PROP_START_TIME, Time.time);
			if (rayDirections == null || rayDirections.Count == 0)
			{
				_rayMatrices = new Matrix4x4[20];
				for (int i = 0; i < _rayMatrices.Length; i++)
				{
					float x = (UnityEngine.Random.value - 0.5f) * shootSpread;
					float y = (UnityEngine.Random.value - 0.5f) * shootSpread;
					Vector3 direction = tip.forward + tip.right * x + tip.up * y;
					_rayMatrices[i] = Matrix4x4.TRS(tip.position, Quaternion.LookRotation(direction), Vector3.one);
				}
			}
			else
			{
				_rayMatrices = new Matrix4x4[rayDirections.Count];
				for (int i = 0; i < _rayMatrices.Length; i++)
				{
					_rayMatrices[i] = Matrix4x4.TRS(tip.position, Quaternion.LookRotation(rayDirections[i]), Vector3.one);
				}
			}
			if (_playCoroutine != null)
			{
				StopCoroutine(_playCoroutine);
			}
			_playCoroutine = PlayCoroutine();
			StartCoroutine(_playCoroutine);
		}

		private IEnumerator PlayCoroutine()
		{
			float timer = 0f;
			while (timer < _duration + 0.05f)
			{
				timer += Time.deltaTime;
				Graphics.DrawMeshInstanced(_rayMesh, 0, _rayMaterial, _rayMatrices);
				yield return null;
			}
		}
	}
}
