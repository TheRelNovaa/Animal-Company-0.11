using System;
using UnityEngine;
using System.Collections.Generic;
using SimpleJSON;

namespace SpatialSys.ObservableState
{
	public static class ImmerPatchConverter
	{
		private static Dictionary<OperationType, string> _opTypePairs = new Dictionary<OperationType, string> { { OperationType.Set, "replace" }, { OperationType.Add, "add" }, { OperationType.Insert, "add" }, { OperationType.Remove, "remove" }, { OperationType.Delete, "remove" } };

		public static ImmerPatch FromStateOp<T>(StateOperation<T> op)
		{
			if (!TryConvertToImmerPatchType(op.opType, out string patchType))
			{
				return null;
			}
			if (op.state is IStatePrimitiveArray)
			{
				return null;
			}
			JSONObject patch = new JSONObject();
			patch["op"] = patchType;
			if (patchType == "replace")
			{
				patch["value"] = op.state.serialization.PrimitiveToJSON(op.param1);
				patch["path"] = GetPath(op.state);
				return new ImmerPatch(patch, null);
			}
			if (patchType == "remove")
			{
				JSONArray removePath = GetPath(op.state);
				if (op.state is StatePrimitiveSet<T>)
				{
					patch["op"] = "replace";
					patch["value"] = op.state.ToJSON((Predicate<IStateObject>)null, false);
				}
				else
				{
					removePath.Add(op.param1.ToString());
				}
				patch["path"] = removePath;
				return new ImmerPatch(patch, null);
			}
			if (patchType == "add")
			{
				JSONArray path = GetPath(op.state);
				IStateObject child = null;
				JSONNode value = null;
				if (op.state is IStateKeyedCollection<T> collection)
				{
					if (!collection.TryFindChild(op.param1, out child))
					{
						return null;
					}
					value = child.ToJSON((Predicate<IStateObject>)null, false);
				}
				else if (op.state is IStatePrimitiveSet)
				{
					value = op.state.serialization.PrimitiveToJSON(op.param1);
					path.Add("-");
				}
				if (!(op.state is IStatePrimitiveSet))
				{
					path.Add(typeof(T).IsEnum ? ((Enum)(object)op.param1).ToString("D") : op.param1.ToString());
				}
				patch["value"] = value;
				patch["path"] = path;
				return new ImmerPatch(patch, child);
			}
			Debug.LogError("Unexpected patch type in ImmerPatchConverter: " + patchType);
			return null;
		}

		public static bool TryConvertToImmerPatchType(OperationType operationType, out string immerPatchOpType)
		{
			return _opTypePairs.TryGetValue(operationType, out immerPatchOpType);
		}

		public static JSONArray GetPath(IStateObject obj)
		{
			JSONArray path = new JSONArray();
			GetPathRecursive(obj, path);
			return path;
		}

		private static void GetPathRecursive(IStateObject obj, JSONArray pathArray)
		{
			if (obj is IStateRoot)
			{
				return;
			}
			GetPathRecursive(obj.parentStateObject, pathArray);
			pathArray.Add(obj.stateName);
		}
	}
}
