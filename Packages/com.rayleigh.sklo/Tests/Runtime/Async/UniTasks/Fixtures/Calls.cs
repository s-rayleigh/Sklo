// Generated from Tests/Runtime/Async/Tasks/Fixtures/Calls.cs by Tools/sync-flavours.sh.
// Edit that file and rerun the script instead of this one.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Rayleigh.Sklo.Layers;
using Rayleigh.Sklo.Screens;

namespace Rayleigh.Sklo.Tests.Async.UniTasks
{
    /// <summary>
    /// A call of OnShow, OnHide or OnTransition of a test screen or layer.
    /// </summary>
    public sealed class Call
    {
        /// <summary>
        /// Type and callback, such as "LayerA.Transition".
        /// </summary>
        public readonly string Name;

        /// <summary>
        /// Arguments of the screen or layer when the callback started, or null for one without arguments.
        /// </summary>
        public readonly string Args;

        /// <summary>
        /// The screen, or the screen of the layer, when the callback started.
        /// </summary>
        public readonly BaseScreen Screen;

        public readonly CancellationToken Token;
        public readonly bool CanceledAtStart;

        public Call(string name, string args, BaseScreen screen, CancellationToken token)
        {
            Name = name;
            Args = args;
            Screen = screen;
            Token = token;
            CanceledAtStart = token.IsCancellationRequested;
        }

        /// <summary>
        /// The callback has returned normally.
        /// </summary>
        public bool Finished { get; internal set; }

        public override string ToString() => Args is null ? Name : $"{Name}({Args})";
    }

    public static class Calls
    {
        public static readonly List<Call> All = new();

        /// <summary>
        /// Invoked when a callback starts, before it is held by a gate.
        /// </summary>
        public static Action<Call> Started;

        /// <summary>
        /// Calls as strings, such as "ArgLayer.Show(one)".
        /// </summary>
        public static string[] Names => All.Select(call => call.ToString()).ToArray();

        public static void Reset()
        {
            All.Clear();
            Started = null;
        }

        internal static async UniTask Run(object owner, string callback, string args,
            CancellationToken cancellationToken)
        {
            var screen = owner as BaseScreen ?? ((BaseScreenLayer)owner).Screen;
            var call = new Call($"{owner.GetType().Name}.{callback}", args, screen, cancellationToken);
            All.Add(call);
            Started?.Invoke(call);
            await Gates.Wait(call.Name, cancellationToken);
            call.Finished = true;
        }
    }
}
