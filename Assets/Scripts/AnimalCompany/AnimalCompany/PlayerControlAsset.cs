using AnimalCompany.GorillaLocomotion;
using UnityEngine;

namespace AnimalCompany
{
	[CreateAssetMenu(fileName = "PlayerControlAsset", menuName = "PlayerControlAsset", order = 0)]
	public class PlayerControlAsset : ScriptableObject
	{
		public int velocityHistorySize = 8;

		public float maxArmLength = 1.5f;

		public float unStickDistance = 1f;

		public float velocityLimit = 0.4f;

		public float maxJumpSpeed = 6.5f;

		public float jumpMultiplier = 1.1f;

		public float minimumRaycastDistance = 0.05f;

		public float defaultSlideFactor = 0.03f;

		public float defaultPrecision = 0.995f;

		public Vector3 leftHandOffset = Vector3.zero;

		public Vector3 rightHandOffset = Vector3.zero;

		public LayerMask locomotionEnabledLayers;

		public void Setup(Player player)
		{
			player.velocityHistorySize = velocityHistorySize;
			player.maxArmLength = maxArmLength;
			player.unStickDistance = unStickDistance;
			player.velocityLimit = velocityLimit;
			player.maxJumpSpeed = maxJumpSpeed;
			player.jumpMultiplier = jumpMultiplier;
			player.minimumRaycastDistance = minimumRaycastDistance;
			player.defaultSlideFactor = defaultSlideFactor;
			player.defaultPrecision = defaultPrecision;
			player.leftHandOffset = leftHandOffset;
			player.rightHandOffset = rightHandOffset;
			player.locomotionEnabledLayers = locomotionEnabledLayers;
		}
	}
}
