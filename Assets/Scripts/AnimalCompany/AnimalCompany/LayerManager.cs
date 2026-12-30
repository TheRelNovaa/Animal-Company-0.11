using UnityEngine;

namespace AnimalCompany
{
	public class LayerManager
	{
		public const int LAYER_ENVIRONMENT = 31;

		public const int LAYER_ENVIRONMENT_INTERACTIVE = 13;

		public const int LAYER_PLAYER = 8;

		public const int LAYER_PLAYERONLYTRIGGER = 20;

		public const int LAYER_KILLZONE = 21;

		public const int LAYER_ITEM = 12;

		public const int LAYER_ITEMHELD = 10;

		public const int LAYER_MONSTER = 11;

		public const int LAYER_NAVPOINT = 15;

		public const int LAYER_LOCALPLAYER = 6;

		public const int LAYER_LOCALPLAYERONLYTRIGGER = 7;

		public const int LAYER_ITEMONLY = 9;

		public const int LAYER_LIGHT_COLLIDER = 26;

		public const int LAYER_SOUND_COLLIDER = 27;

		public static readonly LayerMask environmentLayer = 1 << LAYER_ENVIRONMENT;

		public static readonly LayerMask environmentInteractive = 1 << LAYER_ENVIRONMENT_INTERACTIVE;

		public static readonly LayerMask playerLayer = 1 << LAYER_PLAYER;

		public static readonly LayerMask itemLayer = 1 << LAYER_ITEM;

		public static readonly LayerMask itemHeldLayer = 1 << LAYER_ITEMHELD;

		public static readonly LayerMask detectItemLayer = itemHeldLayer | itemLayer;

		public static readonly LayerMask playerOnlyTriggerLayer = 1 << LAYER_PLAYERONLYTRIGGER;

		public static readonly LayerMask killZoneLayer = 1 << LAYER_KILLZONE;

		public static readonly LayerMask monsterLayer = 1 << LAYER_MONSTER;

		public static readonly LayerMask navPointLayer = 1 << LAYER_NAVPOINT;

		public static readonly LayerMask localPlayerOnlyTriggerLayer = 1 << LAYER_LOCALPLAYERONLYTRIGGER;

		public static readonly LayerMask itemOnlyLayer = 1 << LAYER_ITEMONLY;

		public static readonly LayerMask lightColliderLayer = 1 << LAYER_LIGHT_COLLIDER;

		public static readonly LayerMask soundColliderLayer = 1 << LAYER_SOUND_COLLIDER;
	}
}
