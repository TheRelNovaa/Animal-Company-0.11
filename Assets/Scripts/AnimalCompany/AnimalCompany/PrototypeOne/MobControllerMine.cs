using System.Collections.Generic;
using Fusion;
using UnityEngine;
using UnityEngine.Scripting;

namespace AnimalCompany.PrototypeOne
{
	public class MobControllerMine : NetworkBehaviour, IDamageable
	{
		private const float RESET_TIME = 30f;

		private static readonly Vector3 PLUG_POS_ORIGINAL = Vector3.zero;

		private static readonly Vector3 PLUG_POS_TRIGGERED = new Vector3(0f, -0.04f, 0f);

		[SerializeField]
		private RandomSFX _SFXStep;

		[SerializeField]
		private Explosion _explosionPrefab;

		[SerializeField]
		private GameObject _view;

		[SerializeField]
		private Transform _plugTransform;

		private static HashSet<MobControllerMine> _allMines = new HashSet<MobControllerMine>();

		[Networked]
		private TickTimer resetTimer { get; set; }

		[Networked]
		public bool isStepped { get; set; }

		[Networked]
		[OnChangedRender("HandleIsExplodedChanged")]
		public bool isExploded { get; set; }

		public static IEnumerable<MobControllerMine> allMines => _allMines;

		private void OnDestroy()
		{
			_allMines.Remove(this);
		}

		public override void Spawned()
		{
			base.Spawned();
			_plugTransform.localPosition = PLUG_POS_ORIGINAL;
			HandleIsExplodedChanged();
			_allMines.Add(this);
		}

		public override void Despawned(NetworkRunner runner, bool hasState)
		{
			base.Despawned(runner, hasState);
			_allMines.Remove(this);
		}

		public override void Render()
		{
			base.Render();
			if (isExploded && resetTimer.Expired(Runner))
			{
				Reset();
			}
		}

		private bool IsHand(Collider collider)
		{
			return collider.gameObject.tag == "Hands";
		}

		private void OnTriggerEnter(Collider other)
		{
			if (!isExploded && !isStepped && (!other.isTrigger || IsHand(other)))
			{
				RPC_TriggerEnter();
			}
		}

		private void OnTriggerExit(Collider other)
		{
			if (!isExploded && (!other.isTrigger || IsHand(other)))
			{
				RPC_TriggerExit();
			}
		}

		[Rpc(RpcSources.All, RpcTargets.StateAuthority)]
		public void RPC_TriggerEnter()
		{
			if (!isStepped)
			{
				isStepped = true;
				_plugTransform.localPosition = PLUG_POS_TRIGGERED;
				SFXManager.PlaySFXAsRPC(_SFXStep, transform.position, 1f);
			}
		}

		[Rpc(RpcSources.All, RpcTargets.StateAuthority)]
		public void RPC_TriggerExit()
		{
			if (!isExploded)
			{
				isExploded = true;
				_plugTransform.localPosition = PLUG_POS_ORIGINAL;
				resetTimer = TickTimer.CreateFromSeconds(Runner, RESET_TIME);
				Runner.Spawn(_explosionPrefab, transform.position + transform.up * 0.5f, Quaternion.identity);
				Analytics.Track("MineExploded", ("Position", transform.position));
			}
		}

		private void HandleIsExplodedChanged()
		{
			_view.SetActive(!isExploded);
		}

		private void Reset()
		{
			isExploded = false;
			isStepped = false;
			resetTimer = TickTimer.None;
		}

		public void Hit(int damage, Vector3 position, RandomSFX hitSound, RandomSFX killSound, Vector3 force, string hitName, NetworkBehaviourId source)
		{
			RPC_TriggerExit();
		}

	}
}
