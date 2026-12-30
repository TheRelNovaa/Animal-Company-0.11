using System;
using AnimalCompany.AvatarSystem;
using UnityEngine;

namespace AnimalCompany
{
	public class SkinnedVertexAttachmentPoint : MonoBehaviour
	{
		[SerializeField]
		private AvatarRawBodyPartType _bodyPartType;

		[SerializeField]
		private AvatarView _avatarView;

		[SerializeField]
		private AvatarBodyBones[] _avatarBones;

		[SerializeField]
		private Matrix4x4[] _bindposes;

		[SerializeField]
		private BoneWeight _boneWeight;

		[SerializeField]
		private Vector3 _baseVertexPosition;

		[SerializeField]
		private int _cageVertexIndex;

		[SerializeField]
		private Vector3 _positionOffset;

		private Transform _mainBone;

		private Quaternion _mainBoneRotationOffset;

		private Vector3[] _posBuf = new Vector3[4];

		private void Awake()
		{
			_avatarView.onCageMeshUpdated = (Action<AvatarRawBodyPartType>)Delegate.Combine(_avatarView.onCageMeshUpdated, new Action<AvatarRawBodyPartType>(HandleCageMeshUpdated));
			_mainBone = _avatarView.armature.GetBone(_avatarBones[_boneWeight.boneIndex0]);
			_mainBoneRotationOffset = Quaternion.Inverse(_mainBone.rotation) * transform.rotation;
		}

		private void OnDestroy()
		{
			_avatarView.onCageMeshUpdated = (Action<AvatarRawBodyPartType>)Delegate.Remove(_avatarView.onCageMeshUpdated, new Action<AvatarRawBodyPartType>(HandleCageMeshUpdated));
		}

		private void HandleCageMeshUpdated(AvatarRawBodyPartType partType)
		{
			if (_bodyPartType == partType && _avatarView.TryGetCageVertexAtIndex(_cageVertexIndex, out Vector3 cageVertex))
			{
				_baseVertexPosition = cageVertex + _positionOffset;
			}
		}

		private void CalcPositionWithBone(int boneIndex, ref Vector3 pos)
		{
			Matrix4x4 matrix = _avatarView.armature.GetBone(_avatarBones[boneIndex]).localToWorldMatrix * _bindposes[boneIndex];
			pos = matrix.MultiplyPoint(_baseVertexPosition);
		}

		private void LateUpdate()
		{
			if (_boneWeight.weight0 > 0f)
			{
				CalcPositionWithBone(_boneWeight.boneIndex0, ref _posBuf[0]);
			}
			if (_boneWeight.weight1 > 0f)
			{
				CalcPositionWithBone(_boneWeight.boneIndex1, ref _posBuf[1]);
			}
			if (_boneWeight.weight2 > 0f)
			{
				CalcPositionWithBone(_boneWeight.boneIndex2, ref _posBuf[2]);
			}
			if (_boneWeight.weight3 > 0f)
			{
				CalcPositionWithBone(_boneWeight.boneIndex3, ref _posBuf[3]);
			}
			transform.position = _posBuf[0] * _boneWeight.weight0 + _posBuf[1] * _boneWeight.weight1 + _posBuf[2] * _boneWeight.weight2 + _posBuf[3] * _boneWeight.weight3;
			transform.rotation = _mainBone.rotation * _mainBoneRotationOffset;
		}
	}
}
