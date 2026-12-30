using System.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using AnimalCompany;
using UnityEngine;

namespace SpatialSys.CommandLib
{
	public abstract class Command
	{
		private const LogLevel DEFAULT_LOG_LEVEL = LogLevel.Trace;

		private LogLevel _minLogLevel = DEFAULT_LOG_LEVEL;

		private string _identifier;

		internal Command _parentCommand;

		public CommandState state { get; protected set; }

		public bool propagateAbortToParents { get; set; }

		public string identifier => _parentCommand == null ? _identifier : _parentCommand.identifier + "/" + _identifier;

		public bool hasStarted => state != CommandState.NotStarted;

		public bool isCancelled => state == CommandState.Cancelled || (_parentCommand != null && _parentCommand.isCancelled);

		public bool isAborted => state == CommandState.Aborted || (_parentCommand != null && _parentCommand.isAborted);

		public bool isDone => state == CommandState.Done;

		public bool hasFinalized => isDone || isCancelled || isAborted;

		public Exception abortException { get; protected set; }

		public LogLevel minLogLevel
		{
			get
			{
				if (_parentCommand == null)
				{
					return _minLogLevel;
				}
				LogLevel parentLevel = _parentCommand.minLogLevel;
				return _minLogLevel <= parentLevel ? _minLogLevel : parentLevel;
			}
			set
			{
				_minLogLevel = value;
			}
		}

		public bool silent
		{
			get
			{
				return minLogLevel < LogLevel.Info;
			}
			set
			{
				if (value)
				{
					if (_minLogLevel >= LogLevel.Info)
					{
						_minLogLevel = LogLevel.Warning;
					}
				}
				else if (_minLogLevel <= LogLevel.Debug)
				{
					_minLogLevel = LogLevel.Trace;
				}
			}
		}

		protected Command parentCommand => _parentCommand;

		internal virtual IEnumerable<Command> _childCommands
		{
			get
			{
				yield return null;
			}
		}

		protected Command(string identifier = null, bool propagateAbortToParents = true)
			: base()
		{
			state = CommandState.NotStarted;
			_identifier = identifier ?? GetType().Name;
			this.propagateAbortToParents = propagateAbortToParents;
		}

		public bool Update(float deltaTime)
		{
			if (hasFinalized)
			{
				return true;
			}
			if (state == CommandState.NotStarted)
			{
				Start();
				if (hasFinalized)
				{
					return true;
				}
				state = CommandState.Running;
			}
			if (UpdateInternal(deltaTime))
			{
				MarkDone();
				return true;
			}
			return false;
		}

		protected virtual void Start()
		{
		}

		protected abstract bool UpdateInternal(float deltaTime);

		protected virtual void Finally()
		{
		}

		protected void MarkDone()
		{
			if (hasFinalized)
			{
				return;
			}
			state = CommandState.Done;
			InternalFinalize();
			if (minLogLevel >= LogLevel.Trace)
			{
				Log.Trace(LogChannel.CommandLib, "Command '" + identifier + "' was completed");
			}
		}

		protected internal void Abort(Exception exception)
		{
			Abort(this, exception);
		}

		private void Abort(Command sourceCommand, Exception exception)
		{
			if (hasFinalized)
			{
				return;
			}
			abortException = exception;
			state = CommandState.Aborted;
			if (sourceCommand == this)
			{
				if (minLogLevel >= LogLevel.Error)
				{
					Log.Error(LogChannel.CommandLib, "Command '" + identifier + "' failed with '" + exception.GetType().Name + "'", exception, new Dictionary<string, object>
					{
						{ "CommandID", identifier },
						{ "Command", this }
					});
				}
			}
			else if (minLogLevel >= LogLevel.Warning)
			{
				Log.Warning(LogChannel.CommandLib, "Command '" + identifier + "' was aborted due to exception in '" + sourceCommand.identifier + "'");
			}
			foreach (Command child in _childCommands.Where(c => c != null && c.state == CommandState.Running))
			{
				child.Abort(sourceCommand, exception);
			}
			InternalFinalize();
			if (propagateAbortToParents && _parentCommand != null && !_parentCommand.hasFinalized)
			{
				_parentCommand.Abort(sourceCommand, exception);
			}
		}

		public virtual void Cancel()
		{
			if (hasFinalized)
			{
				return;
			}
			state = CommandState.Cancelled;
			InternalFinalize();
			if (minLogLevel >= LogLevel.Debug)
			{
				Log.Debug(LogChannel.CommandLib, "Command '" + identifier + "' was cancelled");
			}
		}

		private void InternalFinalize()
		{
			try
			{
				Finally();
			}
			catch (Exception exception)
			{
				if (minLogLevel >= LogLevel.Error)
				{
					Log.Error(LogChannel.CommandLib, "Command '" + identifier + "' threw an exception in Finally()", exception, new Dictionary<string, object>
					{
						{ "CommandID", identifier },
						{ "Command", this }
					});
				}
			}
		}

		public static implicit operator Command(AsyncOperation asyncOperation)
		{
			return new WaitUntilCommand(asyncOperation.GetType().Name, elapsedTime => asyncOperation.isDone);
		}

		public static implicit operator Command(CommandHandle commandHandle)
		{
			if (commandHandle.command == null)
			{
				return new WaitForFramesCommand(1);
			}
			return new WaitUntilCommand(commandHandle.command.GetType().Name, elapsedTime => commandHandle.hasFinalized);
		}

		public override string ToString()
		{
			return GetType().Name + "[identifier=" + identifier + "]";
		}
	}
}
