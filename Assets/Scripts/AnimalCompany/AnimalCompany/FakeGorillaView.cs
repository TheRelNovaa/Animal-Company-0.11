using System.Linq;
using SpatialSys.ObservableState;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using AnimalCompany.AvatarSystem;
using UnityEngine;

namespace AnimalCompany
{
	public class FakeGorillaView : MobView
	{
		private static readonly int PROP_BASE_COLOR = Shader.PropertyToID("_BaseColor");

		private const int BLEND_SHAPE_MAD_INDEX = 1;

		[Header("References")]
		[SerializeField]
		private AvatarView _avatarView;

		[SerializeField]
		private PlayerView _playerView;

		[SerializeField]
		private AvatarArmature _armature;

		[SerializeField]
		private SkinnedMeshRenderer _fakeGorillaHeadRenderer;

		[SerializeField]
		private Renderer _teethRenderer;

		[Header("Audio")]
		[SerializeField]
		private AudioSource _audioSourceAggressive;

		private bool _isMad;

		private IEnumerator _animateFaceCoroutine;

		private SkinnedMeshRenderer _headRenderer => _avatarView.headRenderer;

		private Transform _eyeLeft => _avatarView.eyeLeft;

		private Transform _eyeRight => _avatarView.eyeRight;

		public void SetupAvatar(Color color, bool isMad)
		{
			TempStateRoot<UserAvatarState> avatarState = new TempStateRoot<UserAvatarState>();
			avatarState.state.head.value = "bp_head_gorilla";
			avatarState.state.eyeLeft.value = "bp_eye_gorilla";
			avatarState.state.eyeRight.value = "bp_eye_gorilla";
			avatarState.state.torso.value = "bp_torso_gorilla";
			avatarState.state.armLeft.value = "bp_arm_gorilla";
			avatarState.state.armRight.value = "bp_arm_gorilla";
			avatarState.state.butt.value = "bp_butt_gorilla";
			avatarState.state.tail.value = "bp_tail_gorilla";
			avatarState.state.primaryColor.value = color;
			_avatarView.UpdateAvatar(avatarState.state);
			_avatarView.SetColor(color);
			_renderers = _avatarView.bodyRenderers.Append(_teethRenderer).ToArray();
			_fakeGorillaHeadRenderer.material.SetColor(PROP_BASE_COLOR, color);
		}

		public void SetDie(Vector3 force)
		{
			if (_animateFaceCoroutine != null)
			{
				StopCoroutine(_animateFaceCoroutine);
			}
			if (_playerView != null)
			{
				_playerView.SetRagdoll(true, force);
			}
		}

		public void SetRevive()
		{
			if (_playerView != null)
			{
				_playerView.SetRagdoll(false);
			}
		}

		public void SetMad(bool isMad)
		{
			if (_isMad == isMad)
			{
				return;
			}
			_isMad = isMad;
			if (isMad)
			{
				_audioSourceAggressive.Play();
			}
			if (_animateFaceCoroutine != null)
			{
				StopCoroutine(_animateFaceCoroutine);
			}
			_animateFaceCoroutine = AnimateFaceCoroutine(isMad);
			StartCoroutine(_animateFaceCoroutine);
		}

		private IEnumerator AnimateFaceCoroutine(bool isMad)
		{
			if (isMad)
			{
				_headRenderer.enabled = false;
				_fakeGorillaHeadRenderer.enabled = true;
			}
			else
			{
				_teethRenderer.enabled = false;
			}
			float duration = 0.5f;
			float targetValue = isMad ? 100f : 0f;
			float targetScale = isMad ? 1.5f : 1f;
			float currentValue = _fakeGorillaHeadRenderer.GetBlendShapeWeight(BLEND_SHAPE_MAD_INDEX);
			float currentScale = _eyeLeft.localScale.x;
			float t = 0f;
			do
			{
				t += Time.deltaTime / duration;
				_fakeGorillaHeadRenderer.SetBlendShapeWeight(BLEND_SHAPE_MAD_INDEX, Mathf.Lerp(currentValue, targetValue, t));
				Vector3 scale = Vector3.one * Mathf.Lerp(currentScale, targetScale, t);
				_eyeLeft.localScale = scale;
				_eyeRight.localScale = scale;
				yield return null;
			}
			while (t < 1f);
			_fakeGorillaHeadRenderer.SetBlendShapeWeight(BLEND_SHAPE_MAD_INDEX, targetValue);
			_eyeLeft.localScale = Vector3.one * targetScale;
			_eyeRight.localScale = Vector3.one * targetScale;
			if (isMad)
			{
				_teethRenderer.enabled = true;
			}
			else
			{
				_headRenderer.enabled = true;
				_fakeGorillaHeadRenderer.enabled = false;
			}
		}
	}
}
