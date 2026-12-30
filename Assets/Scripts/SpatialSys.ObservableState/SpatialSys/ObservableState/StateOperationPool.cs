using System.Collections.Generic;

namespace SpatialSys.ObservableState
{
	public class StateOperationPool
	{
		private List<Queue<IStateOperation>> _unallocatedStateOperations = new List<Queue<IStateOperation>>();

		private List<HashSet<IStateOperation>> _allocatedStateOperations = new List<HashSet<IStateOperation>>();

		private IStateTypeIDManifest _typeIDManifest;

		public StateOperationPool(IStateTypeIDManifest typeIDManifest)
		{
			_typeIDManifest = typeIDManifest;
			_unallocatedStateOperations = new List<Queue<IStateOperation>>(typeIDManifest.numRegisteredTypes);
			_allocatedStateOperations = new List<HashSet<IStateOperation>>(typeIDManifest.numRegisteredTypes);
		}

		private void GetPoolForType(int typeID, out Queue<IStateOperation> unallocatedQueue)
		{
			while (_unallocatedStateOperations.Count < _typeIDManifest.numRegisteredTypes)
			{
				_unallocatedStateOperations.Add(null);
			}
			while (_allocatedStateOperations.Count < _typeIDManifest.numRegisteredTypes)
			{
				_allocatedStateOperations.Add(null);
			}
			unallocatedQueue = _unallocatedStateOperations[typeID];
			if (unallocatedQueue == null)
			{
				unallocatedQueue = new Queue<IStateOperation>();
				_unallocatedStateOperations[typeID] = unallocatedQueue;
				_allocatedStateOperations[typeID] = new HashSet<IStateOperation>();
			}
		}

		public IStateOperation AllocateInstance<T>(IStateObject state, OperationType opType, T param1, int param1TypeID)
		{
			GetPoolForType(param1TypeID, out Queue<IStateOperation> pool);
			StateOperation<T> operation = pool.Count > 0 ? (StateOperation<T>)pool.Dequeue() : new StateOperation<T>();
			operation.state = state;
			operation.opType = opType;
			operation.param1 = param1;
			operation.param1TypeID = param1TypeID;
			_allocatedStateOperations[param1TypeID].Add(operation);
			return operation;
		}

		public IStateOperation AllocateCopy(IStateOperation operation)
		{
			GetPoolForType(operation.param1TypeID, out Queue<IStateOperation> pool);
			IStateOperation copy;
			if (pool.Count > 0)
			{
				copy = pool.Dequeue();
				copy.CopyFrom(operation);
			}
			else
			{
				copy = operation.Clone();
			}
			_allocatedStateOperations[operation.param1TypeID].Add(copy);
			return copy;
		}

		public void DeallocateInstance(IStateOperation operation)
		{
			operation.Reset();
			GetPoolForType(operation.param1TypeID, out Queue<IStateOperation> pool);
			pool.Enqueue(operation);
			_allocatedStateOperations[operation.param1TypeID].Remove(operation);
		}

		public void DeallocateAll()
		{
			for (int i = 0; i < _allocatedStateOperations.Count; i++)
			{
				HashSet<IStateOperation> allocated = _allocatedStateOperations[i];
				if (allocated == null)
				{
					continue;
				}
				Queue<IStateOperation> pool = _unallocatedStateOperations[i];
				foreach (IStateOperation operation in allocated)
				{
					operation.Reset();
					pool.Enqueue(operation);
				}
				allocated.Clear();
			}
		}
	}
}
