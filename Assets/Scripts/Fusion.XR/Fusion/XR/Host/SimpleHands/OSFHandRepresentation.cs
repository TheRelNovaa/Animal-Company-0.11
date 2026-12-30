using Fusion.XR.Host.Rig;
using UnityEngine;

namespace Fusion.XR.Host.SimpleHands
{
	public class OSFHandRepresentation : MonoBehaviour, IHandRepresentation
	{
		public HandCommand currentCommand;

		public SkinnedMeshRenderer handMeshRenderer;

		public Animator handAnimator;

		[Header("Animation layers and configuration")]
		public string pinchAnimationParameter = "Pinch";

		public string flexAnimationParameter = "Flex";

		public string poseAnimationParameter = "Pose";

		public string pointAnimationLayer = "Point Layer";

		public string thumbAnimationLayer = "Thumb Layer";

		public float maxGripToPinch = 0.05f;

		private int pointAnimationLayerIndex = -1;

		private int thumbAnimationLayerIndex = -1;

		private bool layerIndexFound;

		public bool IsMeshDisplayed => handMeshRenderer.enabled;

		public Material SharedHandMaterial => handMeshRenderer != null ? handMeshRenderer.sharedMaterial : null;

		public bool isVisible { get; set; }

		GameObject IHandRepresentation.gameObject => gameObject;

		private void Awake()
		{
			if (handMeshRenderer == null)
			{
				handMeshRenderer = GetComponentInChildren<SkinnedMeshRenderer>();
			}
			if (handAnimator == null)
			{
				handAnimator = GetComponentInChildren<Animator>();
			}
			if (handAnimator == null)
			{
				handAnimator = GetComponentInParent<Animator>();
			}
		}

		public void DisplayMesh(bool shouldDisplay)
		{
			if (handMeshRenderer && handMeshRenderer.enabled != shouldDisplay)
			{
				handMeshRenderer.enabled = shouldDisplay;
			}
		}

		public virtual void SetHandColor(Color color)
		{
			handMeshRenderer.material.color = color;
		}

		public virtual void SetHandMaterial(Material material)
		{
			handMeshRenderer.sharedMaterial = material;
		}

		public void SetHandCommand(HandCommand command)
		{
			currentCommand = AnalyseCommand(command);
		}

		public virtual HandCommand AnalyseCommand(HandCommand command)
		{
			if (command.indexTouchedCommand == 1f)
			{
				command.triggerCommand = command.triggerCommand * 0.5f + 0.5f;
			}
			if (command.thumbTouchedCommand == 1f && command.triggerCommand >= 0.5f && command.gripCommand < maxGripToPinch)
			{
				command.pinchCommand = 1f - command.triggerCommand;
			}
			return command;
		}

		public virtual void ApplyCommand(HandCommand command)
		{
			command = AnalyseCommand(command);
			if (!layerIndexFound)
			{
				layerIndexFound = true;
				pointAnimationLayerIndex = handAnimator.GetLayerIndex(pointAnimationLayer);
				thumbAnimationLayerIndex = handAnimator.GetLayerIndex(thumbAnimationLayer);
			}
			handAnimator.SetLayerWeight(pointAnimationLayerIndex, 1f - command.triggerCommand);
			handAnimator.SetLayerWeight(thumbAnimationLayerIndex, 1f - command.thumbTouchedCommand);
			handAnimator.SetFloat(flexAnimationParameter, command.gripCommand);
			handAnimator.SetFloat(pinchAnimationParameter, 1f - command.pinchCommand);
			handAnimator.SetInteger(poseAnimationParameter, command.poseCommand);
		}

		private void Update()
		{
			if (isVisible)
			{
				ApplyCommand(currentCommand);
			}
		}

		private void OnBecameVisible()
		{
			isVisible = true;
		}

		private void OnBecameInvisible()
		{
			isVisible = false;
		}
	}
}
