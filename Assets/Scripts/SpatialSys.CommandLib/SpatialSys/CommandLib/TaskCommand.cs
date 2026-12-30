using System.Threading.Tasks;
using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;

namespace SpatialSys.CommandLib
{
	public class TaskCommand<T> : Command
	{
		protected TaskGenerator<T> _taskGenerator;

		private bool _isAsyncComplete;

		private bool _isAsyncError;

		private Exception _exc;

		private CancellationTokenSource _cancellationTokenSource;

		private T _result;

		public T result => _result;

		public TaskCommand(string identifier, TaskGenerator<T> taskGenerator, Command parentCommand = null)
			: base(identifier)
		{
			_parentCommand = parentCommand;
			_taskGenerator = taskGenerator;
		}

		public TaskCommand(TaskGenerator<T> taskGenerator, Command parentCommand = null)
			: base("TaskCommand")
		{
			_parentCommand = parentCommand;
			_taskGenerator = taskGenerator;
		}

		public TaskCommand(string identifier = null)
			: base(identifier)
		{
			_parentCommand = null;
			_taskGenerator = null;
		}

		protected override void Start()
		{
			AwaitTask();
		}

		protected override bool UpdateInternal(float deltaTime)
		{
			if (_isAsyncComplete)
			{
				return true;
			}
			if (!_isAsyncError)
			{
				return false;
			}
			if (!isAborted)
			{
				_cancellationTokenSource?.Cancel();
				throw new Exception(string.Format("Task handled by {0} completed with an error.", this), _exc);
			}
			return true;
		}

		public override void Cancel()
		{
			if (!hasFinalized)
			{
				_cancellationTokenSource?.Cancel();
			}
			base.Cancel();
		}

		private async void AwaitTask()
		{
			try
			{
				_cancellationTokenSource = new CancellationTokenSource();
				_result = await _taskGenerator(_cancellationTokenSource.Token);
				_isAsyncComplete = true;
			}
			catch (Exception exc)
			{
				_isAsyncError = true;
				_exc = exc;
			}
			finally
			{
				_cancellationTokenSource.Dispose();
				_cancellationTokenSource = null;
			}
		}
	}
}
