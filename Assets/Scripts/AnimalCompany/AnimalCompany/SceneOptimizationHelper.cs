using TMPro;
using UnityEngine;

namespace AnimalCompany
{
	public class SceneOptimizationHelper : MonoBehaviour
	{
		[SerializeField]
		private string _materialNameToCheck = "MetalBare01";

		[SerializeField]
		private TMP_FontAsset[] _fontsAllowed;

		[SerializeField]
		private Shader[] _shaderAllowed;
	}
}
