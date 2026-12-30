using UnityEngine;
using System.Threading.Tasks;
using System;
using System.Runtime.CompilerServices;
using RSG;

namespace SpatialSys.CommandLib
{
	public static class Commands
	{
		public static Command Do(Action commandDelegate, bool silent = false)
		{
			return SetCommandSilent(new DelegateCommand(commandDelegate), silent);
		}

		public static Command Do(string identifier, Action commandDelegate, bool silent = false)
		{
			return SetCommandSilent(new DelegateCommand(identifier, commandDelegate), silent);
		}

		public static Command WaitUntil(CommandConditionEval commandDelegate, bool silent = false)
		{
			return SetCommandSilent(new WaitUntilCommand(commandDelegate), silent);
		}

		public static Command WaitUntil(string identifier, CommandConditionEval commandDelegate, bool silent = false)
		{
			return SetCommandSilent(new WaitUntilCommand(identifier, commandDelegate), silent);
		}

		public static Command WaitForFrames(int frameCount, bool silent = false)
		{
			return SetCommandSilent(new WaitForFramesCommand(frameCount), silent);
		}

		public static Command WaitForFrames(string identifier, int frameCount, bool silent = false)
		{
			return SetCommandSilent(new WaitForFramesCommand(identifier, frameCount), silent);
		}

		public static Command WaitForSeconds(float duration, bool silent = false)
		{
			return SetCommandSilent(new WaitForSecondsCommand(duration), silent);
		}

		public static Command WaitForSeconds(string identifier, float duration, bool silent = false)
		{
			return SetCommandSilent(new WaitForSecondsCommand(identifier, duration), silent);
		}

		public static Command Promise(IPromise promise, bool abortOnReject = false, bool silent = false)
		{
			return SetCommandSilent(new WaitForPromiseCommand(promise, abortOnReject), silent);
		}

		public static Command Promise(string identifier, IPromise promise, bool abortOnReject = false, bool silent = false)
		{
			return SetCommandSilent(new WaitForPromiseCommand(identifier, promise, abortOnReject), silent);
		}

		public static Command Promise<T>(IPromise<T> promise, bool abortOnReject = false, bool silent = false)
		{
			return SetCommandSilent(new WaitForPromiseCommand<T>(promise, abortOnReject), silent);
		}

		public static Command Promise<T>(string identifier, IPromise<T> promise, bool abortOnReject = false, bool silent = false)
		{
			return SetCommandSilent(new WaitForPromiseCommand<T>(identifier, promise, abortOnReject), silent);
		}

		public static Command Parallel(params Command[] commands)
		{
			return new ParallelCommand(commands);
		}

		public static Command Parallel(string identifier, params Command[] commands)
		{
			return new ParallelCommand(identifier, commands);
		}

		public static Command Sequence(params Command[] commands)
		{
			return new SequenceCommand(commands);
		}

		public static Command Sequence(string identifier, params Command[] commands)
		{
			return new SequenceCommand(identifier, commands);
		}

		public static Command Condition(CommandCondition condition, Command trueCommand, Command falseCommand, bool silent = false)
		{
			return SetCommandSilent(new ConditionalCommand(condition, trueCommand, falseCommand), silent);
		}

		public static Command Condition(string identifier, CommandCondition condition, Command trueCommand, Command falseCommand, bool silent = false)
		{
			return SetCommandSilent(new ConditionalCommand(identifier, condition, trueCommand, falseCommand), silent);
		}

		public static Command Require(CommandCondition condition, params Command[] sequence)
		{
			return new RequireCommand(condition, sequence);
		}

		public static Command Require(string identifier, CommandCondition condition, params Command[] sequence)
		{
			return new RequireCommand(identifier, condition, sequence);
		}

		public static Command Coroutine(CoroutineGenerator coroutine, bool silent = false)
		{
			return SetCommandSilent(new CoroutineCommand(coroutine), silent);
		}

		public static Command Coroutine(string identifier, CoroutineGenerator coroutine, bool silent = false)
		{
			return SetCommandSilent(new CoroutineCommand(identifier, coroutine), silent);
		}

		public static Command ChooseRandom(params Command[] commands)
		{
			return commands[UnityEngine.Random.Range(0, commands.Length - 1)];
		}

		public static Command ChooseRandom(int seed, params Command[] commands)
		{
			return commands[new System.Random(seed).Next(commands.Length - 1)];
		}

		public static TaskCommand<T> Task<T>(TaskGenerator<T> taskGenerator, bool silent = false, Command parentCommand = null)
		{
			return SetCommandSilent(new TaskCommand<T>(taskGenerator, parentCommand), silent) as TaskCommand<T>;
		}

		public static TaskCommand<T> Task<T>(string identifier, TaskGenerator<T> taskGenerator, bool silent = false, Command parentCommand = null)
		{
			return SetCommandSilent(new TaskCommand<T>(identifier, taskGenerator, parentCommand), silent) as TaskCommand<T>;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static Command SetCommandSilent(Command cmd, bool silent)
		{
			cmd.silent = silent;
			return cmd;
		}
	}
}
