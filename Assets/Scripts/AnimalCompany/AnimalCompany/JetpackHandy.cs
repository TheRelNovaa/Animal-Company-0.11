using System.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Fusion;
using UnityEngine;
using UnityEngine.Scripting;

namespace AnimalCompany
{
	public class JetpackHandy : NetworkBehaviour
	{
		private static readonly int PROP_EMISSION_COLOR = Shader.PropertyToID("_EmissionColor");

		private static readonly int PROP_BASE_COLOR = Shader.PropertyToID("_BaseColor");

		private static readonly Color EMISSION_COLOR_FIRE_ON = new Color(3f, 0.1f, 0f, 1f);

		private static readonly Color EMISSION_COLOR_FIRE_OFF = new Color(0.04f, 0.07f, 0.07f, 1f);

		private static readonly Color COLOR_DARK_GREY = new Color(0.15f, 0.15f, 0.15f, 1f);

		private const float JETPACK_DURATION = 2f;

		private const float AUTO_DESTROY_TIME = 4f;

		private const float JETPACK_FORCE_INITIAL = 7f;

		private const float JETPACK_FORCE = 0.17f;

		[SerializeField]
		private GrabbableItem _grabbable;

		[SerializeField]
		private Transform _jetpackForwardTransform;

		[SerializeField]
		private MeshRenderer _meshRenderer;

		[SerializeField]
		private MeshRenderer _fireRenderer;

		[SerializeField]
		private Transform _fireTransform;

		[SerializeField]
		private AudioSource _audioSource;

		private IEnumerator _jetpackForceCoroutine;

		private IEnumerator _jetpackAnimationCoroutine;

		private bool _isUsed;

		private Vector3 _jetDirection => _jetpackForwardTransform.forward;

		private void Awake()
		{
			_grabbable.onUse = (Action)Delegate.Combine(_grabbable.onUse, new Action(HandleOnUse));
			SetJetpackFireOnOff(false);
		}

		private void OnDestroy()
		{
			_grabbable.onUse = (Action)Delegate.Remove(_grabbable.onUse, new Action(HandleOnUse));
		}

		private void HandleOnUse()
		{
			if (!_isUsed)
			{
				_isUsed = true;
				RPC_UseJetpack();
			}
		}

		[Rpc(RpcSources.All, RpcTargets.StateAuthority)]
		public void RPC_UseJetpack()
		{
			if (_jetpackForceCoroutine != null)
			{
				StopCoroutine(_jetpackForceCoroutine);
			}
			_jetpackForceCoroutine = JetpackForceCoroutine();
			StartCoroutine(_jetpackForceCoroutine);
			RPC_PlayJetpackAnimation();
		}

		private IEnumerator JetpackForceCoroutine()
		{
			_grabbable.AddExternalForce(_jetDirection * JETPACK_FORCE_INITIAL);
			yield return null;
			float timer = 0f;
			do
			{
				timer += Time.deltaTime;
				if (_grabbable.isAttached)
				{
					_grabbable.AddExternalForce(_jetDirection * JETPACK_FORCE);
					if (_grabbable.TryGetHandSide(out HandSide handSide))
					{
						XRInputManager.SendHapticImpulse(handSide, 0.3f, 0.1f);
					}
				}
				else
				{
					_grabbable.itemRigidbody.AddForce(_jetDirection * JETPACK_FORCE, ForceMode.VelocityChange);
				}
				yield return null;
			}
			while (timer < JETPACK_DURATION);
			yield return new WaitForSeconds(AUTO_DESTROY_TIME);
			_grabbable.Despawn();
		}

		[Rpc(RpcSources.StateAuthority, RpcTargets.All)]
		public void RPC_PlayJetpackAnimation()
		{
			if (_jetpackAnimationCoroutine != null)
			{
				StopCoroutine(_jetpackAnimationCoroutine);
			}
			_jetpackAnimationCoroutine = JetpackAnimationCoroutine();
			StartCoroutine(_jetpackAnimationCoroutine);
		}

		private void SetJetpackFireOnOff(bool isOn)
		{
			_meshRenderer.material.SetColor(PROP_EMISSION_COLOR, isOn ? EMISSION_COLOR_FIRE_ON : EMISSION_COLOR_FIRE_OFF);
			_fireRenderer.enabled = isOn;
		}

		private IEnumerator JetpackAnimationCoroutine()
		{
			_audioSource.Play();
			SetJetpackFireOnOff(true);
			float timer = 0f;
			do
			{
				timer += Time.deltaTime;
				float t = timer / JETPACK_DURATION;
				float scale = Mathf.Min(Mathf.Sin(t * Mathf.PI) * 2f, 1f);
				_fireTransform.localScale = new Vector3(1f, 1f, Mathf.Sin(Time.time * 34091.23f) * 0.2f + scale);
				_audioSource.volume = 1f - t * t;
				yield return null;
			}
			while (timer < JETPACK_DURATION);
			_meshRenderer.material.SetColor(PROP_BASE_COLOR, COLOR_DARK_GREY);
			_audioSource.Stop();
			SetJetpackFireOnOff(false);
		}

	}
}
