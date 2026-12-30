using System.Linq;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using AnimalCompany.API;
using Nakama;
using SpatialSys.CommandLib;
using SpatialSys.ObservableState;
using UnityEngine;

namespace AnimalCompany
{
	public sealed class App : MonoBehaviour
	{
		private class FailedActionData
		{
			public BaseAction action;

			public Exception exception;
		}

		[Serializable]
		public class ActionExecutionException : Exception
		{
			public bool isDelayedExecution { get; private set; }

			public ActionExecutionException(string message, bool isDelayedExecution)
				: base(message)
			{
				this.isDelayedExecution = isDelayedExecution;
			}
		}

		private const int MAX_ACTION_EXECUTION_LOG_LENGTH = 9000;

		private static App _instance;

		private static IStateObservationContext _observationContext;

		private static bool _isCurrentlyExecutingAction;

		private static bool _isCurrentlyExecutingDelayedActions;

		private static bool _isCurrentlyNotifyingObservers;

		private static List<BaseAction> _delayedActions;

		private static List<BaseAction> _delayedActionsBuffer;

		private static List<FailedActionData> _failedActionsData = new List<FailedActionData>();

		private static int _delayActionCurrentDepth;

		private static ConcurrentQueue<BaseAction> _scheduledActions;

		private static List<BaseAction> _scheduledActionsBuffer;

		private static CommandScheduler _parallelCommands;

		private static ConcurrentQueue<Command> _scheduledCommands;

		private static Thread _mainThread;

		private static StringBuilder _actionLogStringBuilder = new StringBuilder();

		private static StringBuilder _logStringBuilder = new StringBuilder();

		public static AppState state { get; private set; }

		public static AppPlatform platform => state.platform.value;

		public static AnimalCompanyAPI api => AnimalCompanyAPI.instance;

		public static ISession apiSession => AnimalCompanyAPI.session;

		public static IEnumerator<Command> runningCommands => _parallelCommands.GetEnumerator();

		public static bool isCurrentlyNotifyingObservers => _isCurrentlyNotifyingObservers;

		private void Awake()
		{
			if (_instance != null)
			{
				Destroy(this);
				throw new InvalidOperationException("There should only be one instance of AnimalCompany.App");
			}
			_instance = this;
			AutoRegisteredTypeIDManifest typeIDManifest = new AutoRegisteredTypeIDManifest(typeof(AppState));
			_observationContext = new AppStateObservationContext(typeIDManifest);
			_observationContext.allowChanges = true;
			state = new AppState(_observationContext, typeIDManifest);
			_observationContext.allowChanges = false;
			_parallelCommands = new CommandScheduler();
			_scheduledActions = new ConcurrentQueue<BaseAction>();
			_scheduledActionsBuffer = new List<BaseAction>();
			_scheduledCommands = new ConcurrentQueue<Command>();
			_mainThread = Thread.CurrentThread;
			_delayedActions = new List<BaseAction>();
			_delayedActionsBuffer = new List<BaseAction>();
		}

		private void OnDestroy()
		{
			_instance = null;
		}

		private void Update()
		{
			ExecuteScheduledActions();
			ExecuteScheduledCommands();
		}

		private static void ExecuteScheduledActions()
		{
			if (_scheduledActions.Count < 1)
			{
				return;
			}
			_scheduledActionsBuffer.Clear();
			while (_scheduledActions.TryDequeue(out BaseAction action))
			{
				_scheduledActionsBuffer.Add(action);
			}
			ExecuteAction(_scheduledActionsBuffer);
		}

		private static void ExecuteScheduledCommands()
		{
			while (_scheduledCommands.TryDequeue(out Command command))
			{
				_parallelCommands.Add(command);
			}
			_parallelCommands.Update(Time.deltaTime);
		}

		public static void ExecuteAction(params BaseAction[] actions)
		{
			ExecuteAction(true, actions);
		}

		public static void ExecuteActionSilently(params BaseAction[] actions)
		{
			ExecuteActionSilently((IList<BaseAction>)actions);
		}

		public static void ExecuteAction(IList<BaseAction> actions)
		{
			ExecuteAction(true, actions);
		}

		public static void ExecuteActionSilently(IList<BaseAction> actions)
		{
			ExecuteAction(state.debug.logLevel.value == LogLevel.Trace || state.debug.remoteLogLevel.value == LogLevel.Trace, actions);
		}

		public static void ExecuteActionOrDelay(IList<BaseAction> actions)
		{
			if (!_isCurrentlyNotifyingObservers && !_isCurrentlyExecutingAction)
			{
				ExecuteAction(actions);
			}
			else
			{
				_delayedActions.AddRange(actions);
			}
		}

		public static void ExecuteActionOrDelay(params BaseAction[] actions)
		{
			ExecuteActionOrDelay((IList<BaseAction>)actions);
		}

		private static void ExecuteAction(bool shouldLog, IList<BaseAction> actions, bool executeDelayedActions = true)
		{
			if (actions == null || actions.Count == 0)
			{
				return;
			}
			if (Thread.CurrentThread != _mainThread)
			{
				ActionExecutionException exception = new ActionExecutionException("Cannot execute action while not on the main thread; Use ScheduleAction() instead", _isCurrentlyExecutingDelayedActions);
				Log.Error(LogChannel.AppActionScheduler, exception, new Dictionary<string, object> { { "FailedActions", GetActionsDebugStr(actions) } });
				throw exception;
			}
			if (_isCurrentlyExecutingAction)
			{
				ActionExecutionException exception = new ActionExecutionException("Cannot execute action while another action is already executing", _isCurrentlyExecutingDelayedActions);
				Log.Error(LogChannel.AppActionScheduler, exception, new Dictionary<string, object> { { "FailedActions", GetActionsDebugStr(actions) } });
				throw exception;
			}
			if (_isCurrentlyNotifyingObservers)
			{
				ActionExecutionException exception = new ActionExecutionException("Cannot execute action while observers are notified of state changes", _isCurrentlyExecutingDelayedActions);
				exception.Data.Add("FailedActions", GetActionsDebugStr(actions));
				throw exception;
			}
			bool logInfo = shouldLog && Log.IsEnabled(LogLevel.Info, LogChannel.AppActionScheduler);
			bool logDebug = shouldLog && Log.IsEnabled(LogLevel.Debug, LogChannel.AppActionScheduler);
			_logStringBuilder.Clear();
			_observationContext.allowChanges = true;
			_isCurrentlyExecutingAction = true;
			bool allSilent = true;
			int operationIndex = 0;
			for (int i = 0; i < actions.Count; i++)
			{
				BaseAction action = actions[i];
				if (action == null)
				{
					continue;
				}
				try
				{
					allSilent &= action.silent;
					action.Execute(state);
					if (!logInfo)
					{
						continue;
					}
					if (!action.silent && _logStringBuilder.Length < MAX_ACTION_EXECUTION_LOG_LENGTH)
					{
						_logStringBuilder.Append(string.Format("\n - {0} ({1} changes)", action, _observationContext.observedOperations.Count - operationIndex));
						if (_logStringBuilder.Length > MAX_ACTION_EXECUTION_LOG_LENGTH)
						{
							_logStringBuilder.Append("\n(TRUNCATED)");
						}
						if (logDebug && _logStringBuilder.Length < MAX_ACTION_EXECUTION_LOG_LENGTH)
						{
							while (operationIndex < _observationContext.observedOperations.Count)
							{
								IStateOperation operation = _observationContext.observedOperations[operationIndex];
								if (operation.opType != OperationType.Dispose)
								{
									_logStringBuilder.Append("\n     - ");
									operation.AppendReadableDebugString(_logStringBuilder);
									if (_logStringBuilder.Length > MAX_ACTION_EXECUTION_LOG_LENGTH)
									{
										_logStringBuilder.Append("\n(TRUNCATED)");
										break;
									}
								}
								operationIndex++;
							}
						}
					}
					operationIndex = _observationContext.observedOperations.Count;
				}
				catch (Exception exception)
				{
					_failedActionsData.Add(new FailedActionData { action = action, exception = exception });
				}
			}
			_isCurrentlyExecutingAction = false;
			_observationContext.allowChanges = false;
			if (logInfo && !allSilent)
			{
				Log.Info(LogChannel.AppActionScheduler, string.Format("ExecuteAction: {0} ({1} changes)", GetActionsDebugStr(actions), _observationContext.observedOperations.Count) + _logStringBuilder.ToString());
				_logStringBuilder.Clear();
			}
			if (_failedActionsData.Count > 0 && Log.IsEnabled(LogLevel.Error, LogChannel.AppActionScheduler))
			{
				foreach (FailedActionData failedAction in _failedActionsData)
				{
					Log.Error(LogChannel.AppActionScheduler, failedAction.action.GetType().Name + " threw an exception", failedAction.exception, new Dictionary<string, object> { { "Action", failedAction.action } });
				}
			}
			try
			{
				_isCurrentlyNotifyingObservers = true;
				_observationContext.NotifyObserversAndReset(!allSilent && shouldLog);
				_isCurrentlyNotifyingObservers = false;
			}
			catch (Exception exception)
			{
				Log.Error(LogChannel.AppActionScheduler, exception);
				throw;
			}
			if (_delayedActions.Count > 0 && executeDelayedActions)
			{
				ExecuteDelayedActionsIfNecessary();
			}
		}

		public static void ExecuteDelayedActionsIfNecessary()
		{
			if (_delayedActions == null || _delayedActions.Count == 0)
			{
				return;
			}
			_delayedActionsBuffer.Clear();
			_delayedActionsBuffer.AddRange(_delayedActions);
			_delayedActions.Clear();
			if (_delayActionCurrentDepth > 4)
			{
				_delayActionCurrentDepth = 0;
				OverflowException exception = new OverflowException("ExecuteActionOrDelay max allowed depth reached. Are you in an infinite loop of execute->notify->execute->notify?");
				Log.Error(LogChannel.AppActionScheduler, exception);
				throw exception;
			}
			_isCurrentlyExecutingDelayedActions = true;
			_delayActionCurrentDepth++;
			try
			{
				ExecuteAction(_delayedActionsBuffer);
			}
			finally
			{
				_delayActionCurrentDepth = Math.Max(0, _delayActionCurrentDepth - 1);
				_isCurrentlyExecutingDelayedActions = false;
			}
		}

		public static void ScheduleAction(params BaseAction[] actions)
		{
			if (actions == null || actions.Length == 0)
			{
				return;
			}
			if (Log.IsEnabled(LogLevel.Info, LogChannel.AppActionScheduler))
			{
				Log.Info(LogChannel.AppActionScheduler, "App.ScheduleAction(s) " + GetActionsDebugStr(actions));
			}
			foreach (BaseAction action in actions)
			{
				_scheduledActions.Enqueue(action);
			}
		}

		private static string GetActionsDebugStr(IList<BaseAction> actions)
		{
			if (actions.Count < 2)
			{
				return BaseAction.GetTypeNameStripped(actions[0].GetType());
			}
			_actionLogStringBuilder.Clear();
			int count = Math.Min(5, actions.Count);
			for (int i = 0; i < count; i++)
			{
				_actionLogStringBuilder.Append(actions[i] == null ? "null" : BaseAction.GetTypeNameStripped(actions[i].GetType()));
				if (i < count - 1)
				{
					_actionLogStringBuilder.Append(", ");
				}
			}
			if (count < actions.Count)
			{
				_actionLogStringBuilder.Append(", ...");
			}
			return "ActionSequence[" + _actionLogStringBuilder.ToString() + "]";
		}

		public static CommandHandle ExecuteCommand(Command command, bool silent = false)
		{
			if (Thread.CurrentThread != _mainThread)
			{
				Exception exception = new Exception("Cannot execute commands while not on the main thread; Use ScheduleCommand() instead");
				Log.Error(LogChannel.AppActionScheduler, exception, new Dictionary<string, object> { { "Command", command } });
				throw exception;
			}
			if (command == null)
			{
				return CommandHandle.Default;
			}
			if (silent)
			{
				command.silent = true;
			}
			if (!command.silent || Log.IsEnabled(LogLevel.Trace, LogChannel.AppCommandScheduler))
			{
				Log.Info(LogChannel.AppCommandScheduler, "App.ExecuteCommand " + command.identifier, new Dictionary<string, object> { { "Command", command } });
			}
			if (command.Update(0f))
			{
				return CommandHandle.Default;
			}
			return _parallelCommands.Add(command);
		}

		public static CommandHandle ScheduleCommand(Command command, bool silent = false)
		{
			if (command == null)
			{
				return CommandHandle.Default;
			}
			if (silent)
			{
				command.silent = true;
			}
			if (!command.silent || Log.IsEnabled(LogLevel.Trace, LogChannel.AppCommandScheduler))
			{
				Log.Info(LogChannel.AppCommandScheduler, "App.ScheduleCommand " + command.identifier, new Dictionary<string, object> { { "Command", command } });
			}
			if (Thread.CurrentThread == _mainThread)
			{
				return _parallelCommands.Add(command);
			}
			_scheduledCommands.Enqueue(command);
			return new CommandHandle(command);
		}

		public static void RegisterObserver(ObserverDelegate observer, params IStateObject[] state)
		{
			_observationContext.RegisterObserver(observer, ObservationScope.All, state);
		}

		public static void RegisterObserverForChildren(ObserverDelegate observer, params IStateObject[] state)
		{
			_observationContext.RegisterObserver(observer, ObservationScope.Children, state);
		}

		public static void RegisterObserverForSelf(ObserverDelegate observer, params IStateObject[] state)
		{
			_observationContext.RegisterObserver(observer, ObservationScope.Self, state);
		}

		public static void RegisterKeyObserver(ObserverDelegate observer, object key, params IStateDictionary[] dictionaries)
		{
			_observationContext.RegisterKeyObserver(observer, key, ObservationScope.All, dictionaries);
		}

		public static void RegisterKeyObserverForChildren(ObserverDelegate observer, object key, params IStateDictionary[] dictionaries)
		{
			_observationContext.RegisterKeyObserver(observer, key, ObservationScope.Children, dictionaries);
		}

		public static void RegisterKeyObserverForSelf(ObserverDelegate observer, object key, params IStateDictionary[] dictionaries)
		{
			_observationContext.RegisterKeyObserver(observer, key, ObservationScope.Self, dictionaries);
		}

		public static void DeregisterObserver(ObserverDelegate observer)
		{
			_observationContext.DeregisterObserver(observer);
		}
	}
}
