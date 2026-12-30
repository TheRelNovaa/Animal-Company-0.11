using System.Linq;
using System.Text;

namespace SpatialSys.ObservableState
{
	public class StateOperation<T> : IStateOperation
	{
		private const string REDACTED_VALUE_STRING = "[REDACTED]";

		private const string NULL_VALUE_STRING = "null";

		public IStateObject state { get; set; }

		public OperationType opType { get; set; }

		public T param1 { get; set; }

		public int param1TypeID { get; set; }

		public StateOperation()
		{
		}

		public StateOperation(IStateObject state, OperationType opType, T param1, int param1TypeID)
		{
			this.state = state;
			this.opType = opType;
			this.param1 = param1;
			this.param1TypeID = param1TypeID;
		}

		public void Reset()
		{
			state = null;
			opType = OperationType.None;
			param1 = default(T);
		}

		public void CopyFrom(IStateOperation other)
		{
			StateOperation<T> operation = (StateOperation<T>)other;
			state = operation.state;
			opType = operation.opType;
			param1 = operation.param1;
			param1TypeID = operation.param1TypeID;
		}

		public IStateOperation Clone()
		{
			return new StateOperation<T>(state, opType, param1, param1TypeID);
		}

		public override string ToString()
		{
			string text = null;
			if (opType == OperationType.Set)
			{
				text = (state as IStatePrimitive).isSensitiveData ? REDACTED_VALUE_STRING : (state as IStatePrimitiveArray)?.ContentsToString(param1);
			}
			if (string.IsNullOrEmpty(text))
			{
				text = param1 == null ? NULL_VALUE_STRING : param1.ToString();
			}
			return string.Format("StateOperation[opType={0}, param1={1}, state=\"{2}\"]", opType, text, state.stateNameFull);
		}

		public void AppendReadableDebugString(StringBuilder sb)
		{
			switch (opType)
			{
				case OperationType.Set:
					if ((state as IStatePrimitive).isSensitiveData)
					{
						sb.Append("Set     " + state.stateNameFull + " = " + REDACTED_VALUE_STRING);
					}
					else if (state is IStatePrimitiveArray array)
					{
						sb.Append("Set     " + state.stateNameFull + " = " + array.ContentsToString(param1));
					}
					else
					{
						sb.Append("Set     " + state.stateNameFull + " = " + (param1 == null ? NULL_VALUE_STRING : param1.ToString()));
					}
					break;
				case OperationType.Add:
				case OperationType.Remove:
				case OperationType.Insert:
				case OperationType.Delete:
				case OperationType.MathAdd:
					sb.Append(string.Format("{0,-7} {1}[{2}]", opType, state.stateNameFull, param1));
					break;
				case OperationType.Dispose:
					sb.Append("Dispose " + state.stateNameFull);
					break;
				case OperationType.SetSyncRate:
					sb.Append(string.Format("Set     {0}.syncRate = {1}", state.stateNameFull, param1));
					break;
				case OperationType.MathMultiply:
					sb.Append(string.Format("MathMul {0}[{1}]", state.stateNameFull, param1));
					break;
			}
		}

		public ImmerPatch ToImmerPatch()
		{
			return ImmerPatchConverter.FromStateOp(this);
		}
	}
}
