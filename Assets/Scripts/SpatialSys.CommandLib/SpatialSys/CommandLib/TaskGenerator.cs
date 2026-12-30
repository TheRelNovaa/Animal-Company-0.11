using System.Threading;
using System.Threading.Tasks;

namespace SpatialSys.CommandLib
{
	public delegate Task<T> TaskGenerator<T>(CancellationToken token);
}
