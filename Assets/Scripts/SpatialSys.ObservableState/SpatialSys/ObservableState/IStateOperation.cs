using System.Text;

namespace SpatialSys.ObservableState
{
	public interface IStateOperation
	{
		IStateObject state { get; set; }

		OperationType opType { get; set; }

		int param1TypeID { get; set; }

		void Reset();

		IStateOperation Clone();

		void CopyFrom(IStateOperation op);

		void AppendReadableDebugString(StringBuilder sb);

		ImmerPatch ToImmerPatch();
	}
}
