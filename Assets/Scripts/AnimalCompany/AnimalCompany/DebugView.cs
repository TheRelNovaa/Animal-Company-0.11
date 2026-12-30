using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace AnimalCompany
{
	public class DebugView : MonoBehaviour
	{
		private static DebugView _instance;

		[SerializeField]
		private TextMeshProUGUI _textDebug;

		[SerializeField]
		private XRBaseController _xrControllerLeft;

		private Dictionary<string, string> _textsToShow = new Dictionary<string, string>();

		private bool _needUpdateText;

		private void Awake()
		{
			if (_instance == null)
			{
				_instance = this;
			}
			else
			{
				Destroy(gameObject);
			}
			_textDebug.material.SetInt("unity_GUIZTestMode", 4);
		}

		public static void AddText(string key, string text)
		{
			if (_instance._textsToShow.ContainsKey(key))
			{
				_instance._textsToShow[key] = text;
			}
			else
			{
				_instance._textsToShow.Add(key, text);
			}
			_instance._needUpdateText = true;
		}

		private void Update()
		{
			if (!_needUpdateText)
			{
				return;
			}
			_needUpdateText = false;
			_textDebug.text = "";
			foreach (KeyValuePair<string, string> text in _textsToShow)
			{
				_textDebug.text = _textDebug.text + text.Value + "\n";
			}
		}
	}
}
