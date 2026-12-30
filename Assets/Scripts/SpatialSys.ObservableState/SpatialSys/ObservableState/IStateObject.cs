using System;
using System.Collections.Generic;
using SimpleJSON;

namespace SpatialSys.ObservableState
{
	public interface IStateObject
	{
		string stateName { get; }

		string stateNameFull { get; }

		bool stateChangedSelf { get; set; }

		IStateObject parentStateObject { get; }

		int childCount { get; }

		IEnumerable<IStateObject> childStateObjects { get; }

		bool disposed { get; }

		IStateRoot root { get; }

		IStateSerialization serialization { get; }

		bool isSensitiveData { get; set; }

		bool isLeafObject { get; }

		bool isIndexedCollection { get; }

		bool serialize { get; }

		bool isDerivedState { get; }

		void ApplyOperation(IStateOperation operation);

		JSONNode ToJSON(IList<IStateObject> filterStates, bool includeSyncRate = true);

		JSONNode ToJSON(Predicate<IStateObject> filter = null, bool includeSyncRate = true);

		void FromJSON(JSONNode json);

		bool IsChildOf(IStateObject parent);

		bool TryFindChild(object childObjectKey, out IStateObject result);

		bool TryFindChildByPath(string relativePath, out IStateObject result);

		void Reset(bool recursively = true);

		void CopyTo(IStateObject other);
	}
}
