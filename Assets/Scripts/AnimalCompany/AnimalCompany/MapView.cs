using System.Collections.Generic;
using AnimalCompany.PrototypeOne;
using UnityEngine;
using UnityEngine.UI;

namespace AnimalCompany
{
	public class MapView : MonoBehaviour
	{
		[SerializeField]
		private MapIconView _playerIconPrefab;

		[SerializeField]
		private MapIconView _mobIconPrefab;

		[SerializeField]
		private MapIconView _lootIconPrefab;

		[SerializeField]
		private RectTransform _mapIconsRoot;

		[SerializeField]
		private Image _gridBackground;

		[SerializeField]
		private RectTransform _anchoredRoot;

		[SerializeField]
		private bool _useRelativeLocations = true;

		[SerializeField]
		private bool _useChannels = true;

		[SerializeField]
		private float _maxScanDistance = 50f;

		private MapIconView[] _playerIconPool;

		private MapIconView[] _mobIconPool;

		private MapIconView[] _lootIconPool;

		private const float POS_MULTIPLIER = 2f;

		private void Awake()
		{
			SetupMobIconPool();
			SetupLootIconPool();
			SetupPlayerIconPool();
		}

		private void SetupPlayerIconPool()
		{
			_playerIconPool = new MapIconView[12];
			for (int i = 0; i < _playerIconPool.Length; i++)
			{
				_playerIconPool[i] = Instantiate(_playerIconPrefab.gameObject, _mapIconsRoot.transform).GetComponent<MapIconView>();
				DeactivateMapIcon(_playerIconPool[i]);
			}
		}

		private void SetupMobIconPool()
		{
			_mobIconPool = new MapIconView[15];
			for (int i = 0; i < _mobIconPool.Length; i++)
			{
				_mobIconPool[i] = Instantiate(_mobIconPrefab.gameObject, _mapIconsRoot.transform).GetComponent<MapIconView>();
				DeactivateMapIcon(_mobIconPool[i]);
			}
		}

		private void SetupLootIconPool()
		{
			_lootIconPool = new MapIconView[40];
			for (int i = 0; i < _lootIconPool.Length; i++)
			{
				_lootIconPool[i] = Instantiate(_lootIconPrefab.gameObject, _mapIconsRoot.transform).GetComponent<MapIconView>();
				DeactivateMapIcon(_lootIconPool[i]);
			}
		}

		private void DeactivateMapIcon(MapIconView icon)
		{
			if (icon.gameObject.activeSelf)
			{
				icon.gameObject.SetActive(false);
			}
		}

		private void Update()
		{
			if (_anchoredRoot != null)
			{
				_anchoredRoot.anchoredPosition = new Vector2(transform.position.x * -POS_MULTIPLIER, transform.position.z * -POS_MULTIPLIER);
			}
		}

		public void UpdateLootLocations(IEnumerable<GrabbableItem> items)
		{
			int index = 0;
			foreach (GrabbableItem item in items)
			{
				if (index >= _lootIconPool.Length)
				{
					break;
				}
				if (item.isAttached || !item.isVisible)
				{
					continue;
				}
				MapIconView icon = _lootIconPool[index];
				Vector3 position = item.transform.position;
				if (_useRelativeLocations)
				{
					position -= transform.position;
				}
				if ((item.transform.position - transform.position).sqrMagnitude > _maxScanDistance * _maxScanDistance)
				{
					continue;
				}
				icon.rectTransform.anchoredPosition = new Vector2(position.x, position.z) * POS_MULTIPLIER;
				if (!icon.gameObject.activeSelf)
				{
					icon.gameObject.SetActive(true);
				}
				index++;
			}
			for (int i = index; i < _lootIconPool.Length; i++)
			{
				DeactivateMapIcon(_lootIconPool[i]);
			}
		}

		public void UpdateMobLocations(IEnumerable<MobController> mobs, IEnumerable<MobControllerMine> mines)
		{
			int index = 0;
			foreach (MobController mob in mobs)
			{
				if (index >= _mobIconPool.Length)
				{
					break;
				}
				if (mob is AnglerController angler && (angler.phase == AnglerController.Phase.Anticipation || angler.phase == AnglerController.Phase.Chasing))
				{
					continue;
				}
				MapIconView icon = _mobIconPool[index];
				Vector3 position = mob.transform.position;
				if (_useRelativeLocations)
				{
					position -= transform.position;
				}
				if ((mob.transform.position - transform.position).sqrMagnitude > _maxScanDistance * _maxScanDistance)
				{
					continue;
				}
				icon.SetXOut(mob.isDie);
				icon.rectTransform.anchoredPosition = new Vector2(position.x, position.z) * POS_MULTIPLIER;
				if (!icon.gameObject.activeSelf)
				{
					icon.gameObject.SetActive(true);
				}
				index++;
			}
			foreach (MobControllerMine mine in mines)
			{
				if (index >= _mobIconPool.Length)
				{
					break;
				}
				if (mine.isExploded)
				{
					continue;
				}
				MapIconView icon = _mobIconPool[index];
				Vector3 position = mine.transform.position;
				if (_useRelativeLocations)
				{
					position -= transform.position;
				}
				if ((mine.transform.position - transform.position).sqrMagnitude > _maxScanDistance * _maxScanDistance)
				{
					continue;
				}
				icon.rectTransform.anchoredPosition = new Vector2(position.x, position.z) * POS_MULTIPLIER;
				if (!icon.gameObject.activeSelf)
				{
					icon.gameObject.SetActive(true);
				}
				index++;
			}
			for (int i = index; i < _mobIconPool.Length; i++)
			{
				DeactivateMapIcon(_mobIconPool[i]);
			}
		}

		public void UpdatePlayerLocations(IEnumerable<NetPlayer> players, int visiblePlayers)
		{
			int index = 0;
			foreach (NetPlayer player in players)
			{
				if (index >= _playerIconPool.Length)
				{
					break;
				}
				MapIconView icon = _playerIconPool[index];
				if (_useChannels && player.channel != PlayerController.instance.playerChannel)
				{
					continue;
				}
				Vector3 position = player.head.position;
				if (_useRelativeLocations)
				{
					position -= transform.position;
				}
				icon.SetXOut(player.isDie);
				icon.SetIconColor(player.playerColor);
				icon.rectTransform.anchoredPosition = new Vector2(position.x, position.z) * POS_MULTIPLIER;
				icon.rectTransform.localRotation = player.isDie ? Quaternion.identity : Quaternion.Euler(0f, 0f, -player.head.rotation.eulerAngles.y);
				if (!icon.gameObject.activeSelf)
				{
					icon.gameObject.SetActive(true);
				}
				if (player.Object.HasInputAuthority)
				{
					icon.rectTransform.SetAsLastSibling();
				}
				index++;
			}
			for (int i = index; i < _playerIconPool.Length; i++)
			{
				DeactivateMapIcon(_playerIconPool[i]);
			}
		}
	}
}
