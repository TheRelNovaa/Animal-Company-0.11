using Fusion.XR.Host.Rig;
using UnityEngine;
using UnityEngine.Events;

namespace Fusion.XR.Host.Desktop
{
	public class RigSelection : MonoBehaviour
	{
		public enum Mode
		{
			SelectedByUI = 0,
			SelectedByUserPref = 1,
			ForceVR = 2,
			ForceDesktop = 3
		}

		public UnityEvent OnSelectRig;

		public const string RIGMODE_VR = "VR";

		public const string RIGMODE_DESKTOP = "Desktop";

		public const string SETTING_RIGMODE = "RigMode";

		public GameObject connexionHandler;

		public HardwareRig vrRig;

		public HardwareRig desktopRig;

		private Camera rigSelectionCamera;

		public bool forceVROnAndroid = true;

		public bool rigSelected;

		public Mode mode;

		private void Awake()
		{
			rigSelectionCamera = GetComponentInChildren<Camera>();
			if (connexionHandler)
			{
				connexionHandler.gameObject.SetActive(false);
			}
			else
			{
				Debug.LogError("No connexion handler provided to RigSelection: risk of connection before choosing the appropriate hardware rig !");
			}
			vrRig.gameObject.SetActive(false);
			desktopRig.gameObject.SetActive(false);
			if (forceVROnAndroid)
			{
				EnableVRRig();
				return;
			}
			if (mode == Mode.ForceDesktop)
			{
				EnableDesktopRig();
				return;
			}
			if (mode == Mode.ForceVR)
			{
				EnableVRRig();
				return;
			}
			DisableDebugSelectedByUI();
			if (mode == Mode.SelectedByUserPref)
			{
				string rigMode = PlayerPrefs.GetString(SETTING_RIGMODE);
				if (rigMode != "")
				{
					if (rigMode == RIGMODE_VR)
					{
						EnableVRRig();
					}
					if (rigMode == RIGMODE_DESKTOP)
					{
						EnableDesktopRig();
					}
				}
			}
		}

		protected virtual void DisableDebugSelectedByUI()
		{
			if (mode == Mode.SelectedByUI)
			{
				mode = Mode.SelectedByUserPref;
			}
		}

		protected virtual void OnGUI()
		{
			GUILayout.BeginArea(new Rect(5f, 5f, Screen.width - 10, Screen.height - 10));
			GUILayout.BeginVertical(GUI.skin.window);
			if (GUILayout.Button("VR"))
			{
				EnableVRRig();
			}
			if (GUILayout.Button("Desktop"))
			{
				EnableDesktopRig();
			}
			GUILayout.EndVertical();
			GUILayout.EndArea();
		}

		private void EnableVRRig()
		{
			gameObject.SetActive(false);
			vrRig.gameObject.SetActive(true);
			SetVRPreference();
			OnRigSelected();
		}

		private void EnableDesktopRig()
		{
			gameObject.SetActive(false);
			desktopRig.gameObject.SetActive(true);
			SetDesktopPreference();
			OnRigSelected();
		}

		private void OnRigSelected()
		{
			if (connexionHandler)
			{
				connexionHandler.gameObject.SetActive(true);
			}
			OnSelectRig?.Invoke();
			if (rigSelectionCamera)
			{
				rigSelectionCamera.gameObject.SetActive(false);
			}
			rigSelected = true;
		}

		[ContextMenu("Set preference to desktop")]
		public void SetDesktopPreference()
		{
			PlayerPrefs.SetString(SETTING_RIGMODE, RIGMODE_DESKTOP);
			PlayerPrefs.Save();
		}

		[ContextMenu("Set preference to VR")]
		public void SetVRPreference()
		{
			PlayerPrefs.SetString(SETTING_RIGMODE, RIGMODE_VR);
			PlayerPrefs.Save();
		}
	}
}
