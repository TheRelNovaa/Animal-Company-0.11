using System.Collections.Generic;
using AnimalCompany.GameGen;
using Fusion;
using Unity.AI.Navigation;
using UnityEngine;

namespace AnimalCompany
{
	public class EnvironmentManager : NetworkBehaviour
	{
		private static EnvironmentManager _instance;

		[SerializeField]
		private NavMeshSurface _navMeshSurface;

		[SerializeField]
		private bool _buildNavMeshOnStart = true;

		private static Dictionary<int, List<NavPoint>> _navPoints = new Dictionary<int, List<NavPoint>>();

		private static NavPoint[] _allNavPoints;

		private WaitForSeconds _waitForThirtySeconds = new WaitForSeconds(30f);

		public static EnvironmentManager instance => _instance;

		private void Awake()
		{
			if (_instance == null)
			{
				_instance = this;
			}
			else
			{
				Destroy(this);
			}
		}

		private void OnDestroy()
		{
			if (_instance == this)
			{
				_instance = null;
			}
		}

		public override void Spawned()
		{
			base.Spawned();
			if (_navMeshSurface != null && _buildNavMeshOnStart)
			{
				_navMeshSurface.BuildNavMesh();
			}
		}

	}
}
