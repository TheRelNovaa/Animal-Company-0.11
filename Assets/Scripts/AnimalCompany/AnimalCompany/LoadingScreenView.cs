using TMPro;
using UnityEngine;

namespace AnimalCompany
{
	public class LoadingScreenView : MonoBehaviour
	{
		private static LoadingScreenView _instance;

		[SerializeField]
		private GameObject _loadingTextGO;

		[SerializeField]
		private TextMeshPro _versionText;

		[SerializeField]
		private TextMeshPro _statusText;

		private void Awake()
		{
			if (_instance != null)
			{
				Destroy(gameObject);
				return;
			}
			_instance = this;
			_versionText.text = "v" + Application.version;
			_statusText.gameObject.SetActive(false);
		}

		private void OnDestroy()
		{
			if (_instance == this)
			{
				_instance = null;
			}
		}

		public static void SetStatus(string status, bool showLoading)
		{
			_instance._loadingTextGO.SetActive(showLoading);
			bool hasStatus = !string.IsNullOrEmpty(status);
			_instance._statusText.gameObject.SetActive(hasStatus);
			if (hasStatus)
			{
				_instance._statusText.text = status;
			}
		}
	}
}
