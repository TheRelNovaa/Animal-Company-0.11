using SimpleJSON;

namespace SpatialSys.ObservableState
{
	public class ImmerPatch
	{
		public JSONObject patchJSON;

		public IStateObject newStateObject;

		public ImmerPatch(JSONObject patchJSON, IStateObject newStateObject)
		{
			this.patchJSON = patchJSON;
			this.newStateObject = newStateObject;
		}
	}
}
