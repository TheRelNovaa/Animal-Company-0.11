using UnityEngine;

namespace AnimalCompany
{
	public class MapController : MonoBehaviour
	{
		[SerializeField]
		private MapView _mapView;

		private float _lastPlayerUpdateTime;

		private float _lastScannerUpdateTime;

		private void Update()
		{
			if (Time.time - _lastPlayerUpdateTime <= 0.2f)
			{
				return;
			}
			if ((transform.position - Camera.main.transform.position).sqrMagnitude >= 1f)
			{
				return;
			}
			_mapView.UpdatePlayerLocations(NetPlayer.spawnedPlayers.Values, NetPlayer.spawnedPlayers.Count);
			_lastPlayerUpdateTime = Time.time;
			if (Time.time - _lastScannerUpdateTime <= 0.5f)
			{
				return;
			}
			_mapView.UpdateMobLocations(MobController.spawnedMobs, PrototypeOne.MobControllerMine.allMines);
			_mapView.UpdateLootLocations(GrabbableItem.allLootItems);
			_lastScannerUpdateTime = Time.time;
		}
	}
}
