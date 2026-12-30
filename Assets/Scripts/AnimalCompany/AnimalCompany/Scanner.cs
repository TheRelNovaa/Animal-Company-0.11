using System;
using Fusion;
using UnityEngine;
using UnityEngine.Scripting;

namespace AnimalCompany
{
	public class Scanner : NetworkBehaviour
	{
		[SerializeField]
		private GrabbableItem _grabbable;

		[SerializeField]
		private Camera _camera;

		[SerializeField]
		private Renderer _displayRenderer;

		[SerializeField]
		private Shader _replacementShader;

		[SerializeField]
		private Material _processMaterial;

		private RenderTexture _texture;

		private RenderTexture _viewTexture;

		private const int RENDER_WIDTH = 240;

		private const int RENDER_HEIGHT = 320;

		[Networked]
		[OnChangedRender("HandleIsOnChanged")]
		public bool isOn { get; set; }

		private void Awake()
		{
			_texture = new RenderTexture(RENDER_WIDTH, RENDER_HEIGHT, 16);
			_viewTexture = new RenderTexture(RENDER_WIDTH, RENDER_HEIGHT, 0);
			_camera.targetTexture = _texture;
			_camera.SetReplacementShader(_replacementShader, "RenderType");
			_displayRenderer.material.mainTexture = _viewTexture;
			_grabbable.onUse = (Action)Delegate.Combine(_grabbable.onUse, new Action(HandleToggleUse));
		}

		private void OnDestroy()
		{
			_grabbable.onUse = (Action)Delegate.Remove(_grabbable.onUse, new Action(HandleToggleUse));
		}

		public override void Spawned()
		{
			base.Spawned();
			HandleIsOnChanged();
		}

		[Rpc(RpcSources.All, RpcTargets.StateAuthority)]
		public void RPC_ToggleOnOff()
		{
			isOn = !isOn;
		}

		private void HandleToggleUse()
		{
			RPC_ToggleOnOff();
		}

		private void Update()
		{
			if (Object != null && Object.IsValid && isOn)
			{
				Graphics.Blit(_texture, _viewTexture, _processMaterial);
			}
		}

		private void HandleIsOnChanged()
		{
			_camera.enabled = isOn;
			if (!isOn)
			{
				RenderTexture.active = _viewTexture;
				GL.Clear(true, true, Color.black);
				RenderTexture.active = null;
			}
		}

	}
}
