using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace AnimalCompany
{
	public class MobView : MonoBehaviour
	{
		private static readonly int PROP_COLOR_ADDITIVE = Shader.PropertyToID("_ColorAdditive");

		[ColorUsage(true, true)]
		private static readonly Color COLOR_HIT_ADDITIVE = new Color(4f, 0f, 0f, 1f);

		private static readonly int ANIM_BOOL_ISMOVE = Animator.StringToHash("isMove");

		private static readonly int ANIM_BOOL_ISRUN = Animator.StringToHash("isRun");

		private static readonly int ANIM_FLOAT_WALK_SPEED = Animator.StringToHash("walkSpeed");

		private static readonly int ANIM_FLOAT_RUN_SPEED = Animator.StringToHash("runSpeed");

		private static readonly int ANIM_TRIGGER_ANTICIPATION = Animator.StringToHash("anticipation");

		private static readonly int ANIM_TRIGGER_ATTACK = Animator.StringToHash("attack");

		private static readonly int ANIM_TRIGGER_HIT = Animator.StringToHash("hit");

		private static readonly int ANIM_TRIGGER_SEARCH = Animator.StringToHash("search");

		private static readonly int ANIM_TRIGGER_IDLE = Animator.StringToHash("idle");

		private static readonly int ANIM_BOOL_ISSTUN = Animator.StringToHash("isStun");

		private static readonly int ANIM_BOOL_ISDIE = Animator.StringToHash("isDie");

		[SerializeField]
		protected Animator _animator;

		[SerializeField]
		protected AnimatorOverrideController _animatorOverrideController;

		[SerializeField]
		protected Renderer[] _renderers;

		[Header("Head Look")]
		[SerializeField]
		protected Transform _head;

		[SerializeField]
		protected Transform _headLookAt;

		[SerializeField]
		protected Vector3 _headLookAtOffset = new Vector3(90f, 0f, 0f);

		[SerializeField]
		protected bool _isHeadLookAt = true;

		protected Quaternion _headInitialRotation;

		protected Vector3 _headLookAtInitialPosition;

		protected MobController controller;

		private RandomSFX _footstepSFX;

		private float _footstepVolume = 1f;

		private IEnumerator _hitEffectCoroutine;

		protected bool _isInitialized;

		public bool isMove => _animator.GetBool(ANIM_BOOL_ISMOVE);

		[ContextMenu("Get Renderers")]
		public void GetRenderers()
		{
			_renderers = GetComponentsInChildren<Renderer>();
		}

		protected virtual void Awake()
		{
			_animator.runtimeAnimatorController = _animatorOverrideController;
			if (_headLookAt == null)
			{
				_headLookAt = new GameObject("HeadLookAt").transform;
				_headLookAt.SetParent(transform);
				_headLookAt.position = _head.position + Vector3.forward * 2f;
			}
		}

		public virtual void Setup(MobController mobController)
		{
			_isInitialized = true;
			controller = mobController;
			_headInitialRotation = _head.rotation;
			_headLookAtInitialPosition = _headLookAt.position;
			_footstepSFX = mobController.data.footstepSFX;
		}

		protected virtual void OnDisable()
		{
			if (_hitEffectCoroutine != null)
			{
				StopCoroutine(_hitEffectCoroutine);
				_hitEffectCoroutine = null;
			}
		}

		protected virtual void Update()
		{
			if (_isHeadLookAt)
			{
				Quaternion lookRotation = Quaternion.LookRotation((_headLookAt.position - _head.position).normalized) * Quaternion.Euler(_headLookAtOffset);
				_head.rotation = Quaternion.Slerp(_head.rotation, lookRotation, Time.deltaTime * 10f);
			}
		}

		private void OnDrawGizmos()
		{
			Gizmos.color = Color.yellow;
			Gizmos.DrawWireSphere(_headLookAt.position, 0.1f);
			Gizmos.DrawLine(_head.position, _headLookAt.position);
		}

		public void OnFootStepEvent()
		{
			SFXManager.PlaySFX(_footstepSFX, transform.position, _footstepVolume);
		}

		public void SetFootstepVolume(float volume)
		{
			_footstepVolume = volume;
		}

		public virtual void SetHeadLookAt(bool isHeadLookAt)
		{
			_isHeadLookAt = isHeadLookAt;
			if (!isHeadLookAt && _isInitialized)
			{
				_head.rotation = _headInitialRotation;
				_headLookAt.position = _headLookAtInitialPosition;
			}
		}

		public void SetHeadLookAtPosition(Vector3 position)
		{
			_headLookAt.position = position;
		}

		public virtual void Initialize()
		{
			if (_renderers == null || _renderers.Length == 0)
			{
				_renderers = GetComponentsInChildren<Renderer>();
			}
			foreach (Renderer renderer in _renderers)
			{
				foreach (Material material in renderer.materials)
				{
					material.SetColor(PROP_COLOR_ADDITIVE, Color.black);
				}
			}
		}

		public virtual void SetIdle()
		{
			_animator.SetTrigger(ANIM_TRIGGER_IDLE);
			_animator.SetBool(ANIM_BOOL_ISMOVE, false);
			_animator.SetBool(ANIM_BOOL_ISRUN, false);
		}

		public virtual void SetWalk(float speed = 1f)
		{
			_animator.SetBool(ANIM_BOOL_ISMOVE, true);
			_animator.SetBool(ANIM_BOOL_ISRUN, false);
			_animator.SetFloat(ANIM_FLOAT_WALK_SPEED, speed);
			_animator.SetTrigger(ANIM_TRIGGER_IDLE);
		}

		public virtual void SetRun(float speed = 1f)
		{
			_animator.SetBool(ANIM_BOOL_ISMOVE, true);
			_animator.SetBool(ANIM_BOOL_ISRUN, true);
			_animator.SetFloat(ANIM_FLOAT_RUN_SPEED, speed);
			_animator.SetTrigger(ANIM_TRIGGER_IDLE);
		}

		public virtual void SetAnticipation()
		{
			_animator.SetTrigger(ANIM_TRIGGER_ANTICIPATION);
		}

		public virtual void SetAttack()
		{
			_animator.SetTrigger(ANIM_TRIGGER_ATTACK);
		}

		public virtual void SetHit()
		{
			if (_hitEffectCoroutine != null)
			{
				StopCoroutine(_hitEffectCoroutine);
			}
			_hitEffectCoroutine = HitEffectCoroutine();
			StartCoroutine(_hitEffectCoroutine);
		}

		public virtual void SetStun(bool isStun)
		{
			_animator.SetBool(ANIM_BOOL_ISSTUN, isStun);
		}

		public virtual void SetSearch()
		{
			_animator.SetTrigger(ANIM_TRIGGER_SEARCH);
		}

		public virtual void SetDeath(bool isDie)
		{
			_animator.SetBool(ANIM_BOOL_ISDIE, isDie);
		}

		protected virtual void SetMove(bool isMove, bool isRun, float speed)
		{
			_animator.SetBool(ANIM_BOOL_ISMOVE, isMove);
			_animator.SetBool(ANIM_BOOL_ISRUN, isRun);
			_animator.SetFloat(ANIM_FLOAT_RUN_SPEED, speed);
		}

		private IEnumerator HitEffectCoroutine()
		{
			if (_renderers == null || _renderers.Length == 0)
			{
				_renderers = GetComponentsInChildren<Renderer>();
			}
			foreach (Renderer renderer in _renderers)
			{
				foreach (Material material in renderer.materials)
				{
					material.SetColor(PROP_COLOR_ADDITIVE, COLOR_HIT_ADDITIVE);
				}
			}
			Vector3 scale = transform.lossyScale;
			Vector3 originalPosition = transform.localPosition;
			float time = 0f;
			while (time < 0.2f)
			{
				time += Time.deltaTime;
				transform.localPosition = originalPosition + scale.x * (UnityEngine.Random.insideUnitSphere * 0.05f);
				yield return null;
			}
			transform.localPosition = originalPosition;
			foreach (Renderer renderer in _renderers)
			{
				foreach (Material material in renderer.materials)
				{
					material.SetColor(PROP_COLOR_ADDITIVE, Color.black);
				}
			}
		}
	}
}
