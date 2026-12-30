using System.Collections.Generic;
using UnityEngine;

namespace AnimalCompany
{
	public class NetPlayerView : MonoBehaviour
	{
		[SerializeField]
		private MeshRenderer[] _bodyRenderers;

		[SerializeField]
		private Transform _headTransform;

		[SerializeField]
		private Transform _rightHandTransform;

		[SerializeField]
		private Transform _leftHandTransform;

		[SerializeField]
		private Transform _bodyTransform;

		[SerializeField]
		private Transform _rightArmTransform;

		[SerializeField]
		private Transform _leftArmTransform;

		[SerializeField]
		private Transform _rightShoulderTransform;

		[SerializeField]
		private Transform _leftShoulderTransform;

		private Color _color;

		private Dictionary<Material, Material> _instancedMaterials = new Dictionary<Material, Material>();

		public void Setup()
		{
			foreach (MeshRenderer renderer in _bodyRenderers)
			{
				if (!_instancedMaterials.TryGetValue(renderer.sharedMaterial, out Material material))
				{
					Material sharedMaterial = renderer.sharedMaterial;
					material = new Material(sharedMaterial);
					_instancedMaterials.Add(sharedMaterial, material);
				}
				renderer.sharedMaterial = material;
			}
		}

		public void UpdateBodyView()
		{
			_bodyTransform.position = _headTransform.position - _headTransform.up * 0.15f;
			Vector3 forward = _headTransform.forward;
			forward.y = 0f;
			_bodyTransform.rotation = Quaternion.LookRotation(forward.normalized, Vector3.up);
			_rightArmTransform.position = _rightHandTransform.position;
			_rightArmTransform.rotation = Quaternion.LookRotation((_rightArmTransform.position - _rightShoulderTransform.position + _rightHandTransform.forward).normalized, -_rightHandTransform.right);
			_leftArmTransform.position = _leftHandTransform.position;
			_leftArmTransform.rotation = Quaternion.LookRotation((_leftArmTransform.position - _leftShoulderTransform.position + _leftHandTransform.forward).normalized, -_leftHandTransform.right);
		}

		public void SetColor(Color color)
		{
			_color = color;
			foreach (Material material in _instancedMaterials.Values)
			{
				material.color = color;
			}
		}
	}
}
