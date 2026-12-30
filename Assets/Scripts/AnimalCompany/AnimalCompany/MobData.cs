using UnityEngine;

namespace AnimalCompany
{
	[CreateAssetMenu(fileName = "MobData", menuName = "AnimalCompany/MobData", order = 1)]
	public class MobData : ScriptableObject
	{
		public string monsterName;

		public int health = 100;

		public int attackDamage = 10;

		[Header("AI-Roaming")]
		[Tooltip("Seconds between attacks")]
		public float attackSpeed = 1f;

		[Tooltip("Meter per second")]
		public float[] walkSpeed = new float[] { 3f };

		[Tooltip("Meter per second")]
		public float[] runSpeed = new float[] { 7f, 12f };

		[Tooltip("Degrees per second")]
		public float steeringSpeed = 120f;

		[Tooltip("Seconds")]
		public float timeHoldAtNavPoint = 1f;

		[Header("Physics")]
		public float bodySize = 1f;

		public float attackRange = 0.5f;

		public float attackForce;

		[Header("AI-Chasing")]
		public float[] searchPrecision = new float[] { 3f };

		public float[] searchWidth = new float[] { 100f };

		public float timeChasing = 10f;

		public float timeSearching = 10f;

		[Header("Sense")]
		public float fov = 110f;

		public float[] viewDistance = new float[] { 8f };

		public float hearingDistance = 30f;

		public float hearingSensitivity = 0.5f;

		public float angerMeterToAttack = 1f;

		[Header("Respawn")]
		public bool isRespawnInRandomNavPoint = true;

		public float timeRevive = 60f;

		[Header("Sound")]
		public RandomSFX emergeSFX;

		public RandomSFX encounterSFX;

		public RandomSFX footstepSFX;

		public RandomSFX attackSFX;

		public RandomSFX killSFX;

		public RandomSFX hitSFX;

		public RandomSFX dieSFX;

		public float bodySizeSqr => bodySize * bodySize;

		public float attackRangeSqr => attackRange * attackRange;

		public float hearingDistanceSqr => hearingDistance * hearingDistance;
	}
}
