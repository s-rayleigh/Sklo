using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rayleigh.Sklo.Callbacks;
using Rayleigh.Sklo.ScreenGroups;
using Rayleigh.Sklo.Screens;
using UnityEngine.TestTools;

namespace Rayleigh.Sklo.Tests
{
    public sealed class ScreenStatusTests : ScreenGroupTestBase
    {
        public enum GroupKind
        {
            Slot,
            Stack,
            Set
        }

        [SetUp]
        public void ResetStatusLog() => StatusLog.Reset();

        [TearDown]
        public void ClearStatusLog() => StatusLog.Reset();

        #region Lifetime

        [Test]
        public void FullLifetime_ThroughCallback([Values] GroupKind kind)
        {
            var group = AddGroup(kind);
            var screen = Show<StatusA>(group);
            screen.Hide();
            group.Destroy();

            var expected = new List<string>
            {
                "StatusA:Created>Showing",
                "StatusA:Showing>Shown",
                "StatusA:Shown>Hiding",
                $"StatusA:Hiding>{HiddenStatus(kind)}"
            };
            if (kind == GroupKind.Slot)
                expected.Add("StatusA:InHistory>Discarded");
            CollectionAssert.AreEqual(expected, StatusLog.Callbacks);
            Assert.AreEqual(ScreenStatus.Discarded, screen.Status);
            // The callbacks run while the screen is showing or hiding.
            CollectionAssert.IsSubsetOf(new[] { "StatusA.Show:Showing", "StatusA.Hide:Hiding" }, Log.Entries);
        }

        [Test]
        public void Status_MatchesCallback([Values] GroupKind kind)
        {
            var group = AddGroup(kind);
            Show<StatusA>(group);
            Show<StatusB>(group);
            group.Destroy();

            Assert.IsNotEmpty(StatusLog.Entries);
            foreach (var entry in StatusLog.Entries)
                Assert.AreEqual(entry.Change.Current, entry.StatusAtCall, entry.ToString());
        }

        [Test]
        public void StatusChanged_RaisedAfterCallback([Values] GroupKind kind)
        {
            var group = AddGroup(kind);
            var screen = Show<StatusA>(group);
            StatusLog.Entries.Clear();
            StatusLog.Subscribe(screen);

            screen.Hide();

            var hidden = HiddenStatus(kind);
            CollectionAssert.AreEqual(new[]
            {
                "callback StatusA:Shown>Hiding",
                "event StatusA:Shown>Hiding",
                $"callback StatusA:Hiding>{hidden}",
                $"event StatusA:Hiding>{hidden}"
            }, StatusLog.Entries.Select(entry => $"{entry.Source} {entry}"));
            Assert.IsTrue(StatusLog.Entries.All(entry => entry.Change.Current == entry.StatusAtCall));
        }

        [Test]
        public void FinalStatuses_SetBeforeNotifications()
        {
            var main = Manager.AddSlot();
            var a = main.SwitchTo<StatusA>();
            StatusLog.Entries.Clear();
            ScreenStatus? aWhenBShown = null;
            ScreenStatus? bWhenAInHistory = null;
            StatusLog.Handler = change =>
            {
                if (change.Screen is StatusB && change.Current == ScreenStatus.Shown)
                    aWhenBShown = a.Status;
                if (change.Screen == a && change.Current == ScreenStatus.InHistory)
                    bWhenAInHistory = main.Current.Status;
            };

            main.SwitchTo<StatusB>();

            Assert.AreEqual(ScreenStatus.InHistory, aWhenBShown);
            Assert.AreEqual(ScreenStatus.Shown, bWhenAInHistory);
            // The shown screen is notified first.
            CollectionAssert.AreEqual(new[]
            {
                "StatusA:Shown>Hiding",
                "StatusB:Created>Showing",
                "StatusB:Showing>Shown",
                "StatusA:Hiding>InHistory"
            }, StatusLog.Callbacks);
        }

        [Test]
        public void IsActive_WhileShowingShownOrHiding()
        {
            Assert.IsFalse(new StatusA().IsActive);

            var main = Manager.AddSlot();
            main.SwitchTo<StatusA>();
            main.SwitchTo<StatusB>();
            main.Destroy();

            CollectionAssert.IsSubsetOf(
                new[]
                {
                    ScreenStatus.Showing, ScreenStatus.Shown, ScreenStatus.Hiding, ScreenStatus.InHistory,
                    ScreenStatus.Discarded
                },
                StatusLog.Entries.Select(entry => entry.Change.Current).ToArray());
            foreach (var entry in StatusLog.Entries)
            {
                var active = entry.Change.Current is ScreenStatus.Showing or ScreenStatus.Shown or ScreenStatus.Hiding;
                Assert.AreEqual(active, entry.IsActiveAtCall, entry.ToString());
            }
        }

        #endregion Lifetime

        #region Slot history

        [Test]
        public void SlotHistory_SameReferenceGoesToHistoryAndReturns()
        {
            var main = Manager.AddSlot();
            var a = main.SwitchTo<StatusA>();
            var b = main.SwitchTo<StatusB>();
            Assert.AreEqual(ScreenStatus.InHistory, a.Status);
            StatusLog.Entries.Clear();

            Assert.AreSame(a, main.Back());

            Assert.AreEqual(ScreenStatus.Shown, a.Status);
            Assert.AreEqual(ScreenStatus.Discarded, b.Status);
            CollectionAssert.AreEqual(new[]
            {
                "StatusB:Shown>Hiding",
                "StatusA:InHistory>Showing",
                "StatusA:Showing>Shown",
                "StatusB:Hiding>Discarded"
            }, StatusLog.Callbacks);
            Assert.IsTrue(StatusLog.Entries.Where(entry => entry.Change.Screen is StatusA)
                .All(entry => ReferenceEquals(entry.Change.Screen, a)));
        }

        [Test]
        public void SlotHistory_ExcludedScreenIsDiscarded()
        {
            var main = Manager.AddSlot();
            var a = main.SwitchTo<StatusA>(excludeFromHistory: true);
            main.SwitchTo<StatusB>();

            Assert.AreEqual(ScreenStatus.Discarded, a.Status);
            Assert.IsFalse(main.CanGoBack);
        }

        [Test]
        public void SlotHistory_DroppedEntryIsDiscarded()
        {
            var main = Manager.AddSlot();
            var a = main.SwitchTo<StatusA>();
            var b = main.SwitchTo<StatusB>();
            StatusLog.Entries.Clear();

            // The new screen is the same as the top of history, so the top is dropped.
            var newA = main.SwitchTo<StatusA>();

            Assert.AreNotSame(a, newA);
            Assert.AreEqual(ScreenStatus.Discarded, a.Status);
            Assert.AreEqual(ScreenStatus.Shown, newA.Status);
            Assert.AreEqual(ScreenStatus.Discarded, b.Status);
            Assert.IsFalse(main.CanGoBack);
            CollectionAssert.AreEqual(new[]
            {
                "StatusB:Shown>Hiding",
                "StatusA:Created>Showing",
                "StatusA:Showing>Shown",
                "StatusB:Hiding>Discarded",
                "StatusA:InHistory>Discarded"
            }, StatusLog.Callbacks);
        }

        [Test]
        public void SlotHistory_DiscardedWhenGroupIsDestroyed()
        {
            var main = Manager.AddSlot();
            var a = main.SwitchTo<StatusA>();
            var b = main.SwitchTo<StatusB>();
            var c = main.SwitchTo<StatusC>();
            StatusLog.Entries.Clear();

            main.Destroy();

            Assert.AreEqual(ScreenStatus.Discarded, a.Status);
            Assert.AreEqual(ScreenStatus.Discarded, b.Status);
            Assert.AreEqual(ScreenStatus.Discarded, c.Status);
            CollectionAssert.AreEqual(new[]
            {
                "StatusC:Shown>Hiding",
                "StatusC:Hiding>Discarded",
                "StatusA:InHistory>Discarded",
                "StatusB:InHistory>Discarded"
            }, StatusLog.Callbacks);
        }

        [Test]
        public void SlotHistory_DiscardedWhenEmptyGroupIsDestroyed()
        {
            var main = Manager.AddSlot();
            var a = main.SwitchTo<StatusA>();
            main.Hide();
            Assert.IsTrue(main.IsEmpty);

            main.Destroy();

            Assert.AreEqual(ScreenStatus.Discarded, a.Status);
        }

        #endregion Slot history

        #region Aborts

        [Test]
        public void AbortedShow_ComposeFails_ScreenIsDiscarded([Values] GroupKind kind)
        {
            var group = AddGroup(kind);

            var exception = Assert.Throws<InvalidOperationException>(() => Show<FailingStatusScreen>(group));

            Assert.AreEqual("compose failed", exception.Message);
            CollectionAssert.AreEqual(new[] { "FailingStatusScreen:Created>Discarded" }, StatusLog.Callbacks);
            Assert.IsTrue(group.IsIdle);
            Assert.AreEqual(Provider.Created, Provider.Released);
        }

        [Test]
        public void AbortedShow_ShowingHandlerThrows_ScreenIsDiscarded([Values] GroupKind kind)
        {
            var group = AddGroup(kind);
            StatusLog.Handler = change =>
            {
                if (change.Current == ScreenStatus.Showing)
                    throw new InvalidOperationException("handler failed");
            };

            var exception = Assert.Throws<InvalidOperationException>(() => Show<StatusA>(group));

            Assert.AreEqual("handler failed", exception.Message);
            CollectionAssert.AreEqual(new[] { "StatusA:Created>Showing", "StatusA:Showing>Discarded" },
                StatusLog.Callbacks);
            // The show callback is not called.
            Assert.IsEmpty(Log.Entries);
            Assert.IsTrue(group.IsIdle);
            Assert.AreEqual(Provider.Created, Provider.Released);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void AbortedOperation_RaisesNoScreenAfterEvents()
        {
            var main = Manager.AddSlot();
            var a = main.SwitchTo<StatusA>();
            var events = new List<string>();
            main.BeforeScreenShow += screen => events.Add($"{screen.GetType().Name}.BeforeShow");
            main.AfterScreenShow += screen => events.Add($"{screen.GetType().Name}.AfterShow");
            main.BeforeScreenHide += screen => events.Add($"{screen.GetType().Name}.BeforeHide");
            main.AfterScreenHide += screen => events.Add($"{screen.GetType().Name}.AfterHide");
            StatusLog.Entries.Clear();
            StatusLog.Handler = change =>
            {
                if (change.Screen is StatusB && change.Current == ScreenStatus.Showing)
                    throw new InvalidOperationException("handler failed");
            };

            Assert.Throws<InvalidOperationException>(() => main.SwitchTo<StatusB>());

            // The status notification comes before the "before" events, so BeforeShow is not raised.
            CollectionAssert.AreEqual(new[] { "StatusA.BeforeHide" }, events);
            // The outgoing screen gets its final status without its hide callback.
            CollectionAssert.AreEqual(new[]
            {
                "StatusA:Shown>Hiding",
                "StatusB:Created>Showing",
                "StatusA:Hiding>InHistory",
                "StatusB:Showing>Discarded"
            }, StatusLog.Callbacks);
            Assert.AreEqual(ScreenStatus.InHistory, a.Status);
            Assert.IsNull(main.Current);
            Assert.IsTrue(main.CanGoBack);
        }

        #endregion Aborts

        #region Status checks

        [Test]
        public void Hide_RequiresShown()
        {
            // Created
            Assert.Throws<InvalidOperationException>(() => new StatusA().Hide());

            // Showing and Hiding
            var modals = Manager.AddStack();
            Exception whileShowing = null;
            Exception whileHiding = null;
            StatusLog.Handler = change =>
            {
                var screen = (Screen)change.Screen;
                if (change.Current == ScreenStatus.Showing)
                    whileShowing = Catch(screen.Hide);
                else if (change.Current == ScreenStatus.Hiding)
                    whileHiding = Catch(screen.Hide);
            };
            var a = modals.Push<StatusA>();
            a.Hide();
            StatusLog.Handler = null;
            Assert.IsInstanceOf<InvalidOperationException>(whileShowing);
            Assert.IsInstanceOf<InvalidOperationException>(whileHiding);

            // Discarded
            Assert.AreEqual(ScreenStatus.Discarded, a.Status);
            Assert.Throws<InvalidOperationException>(() => a.Hide());

            // InHistory
            var main = Manager.AddSlot();
            var inHistory = main.SwitchTo<StatusA>();
            var current = main.SwitchTo<StatusB>();
            Assert.Throws<InvalidOperationException>(() => inHistory.Hide());
            Assert.AreSame(current, main.Current);
            Assert.AreEqual(ScreenStatus.Shown, current.Status);
        }

        [Test]
        public void SetHideAll_RequiresEveryScreenShown()
        {
            var overlays = Manager.AddSet();
            var a = overlays.Show<StatusA>();
            var b = overlays.Show<StatusB>();
            Exception hideAllError = null;
            Exception hideError = null;
            var others = new List<string>();
            StatusLog.Handler = change =>
            {
                if (change.Screen is not StatusC || change.Current != ScreenStatus.Showing)
                    return;
                hideAllError = Catch(overlays.HideAll);
                hideError = Catch(() => overlays.Hide((Screen)change.Screen));
                foreach (var screen in new Screen[] { a, b })
                    others.Add($"{screen.Status}:{screen.Layers.Count()}:{screen.Group == overlays}");
            };

            var c = overlays.Show<StatusC>();
            StatusLog.Handler = null;

            Assert.IsInstanceOf<InvalidOperationException>(hideAllError);
            Assert.IsInstanceOf<InvalidOperationException>(hideError);
            // The other screens are not hidden and keep their layers.
            CollectionAssert.AreEqual(new[] { "Shown:1:True", "Shown:1:True" }, others);
            CollectionAssert.AreEqual(new Screen[] { a, b, c }, overlays.Screens);
            Assert.AreEqual(ScreenStatus.Shown, c.Status);

            overlays.HideAll();

            Assert.IsTrue(overlays.IsIdle);
            Assert.IsTrue(new Screen[] { a, b, c }.All(screen => screen.Status == ScreenStatus.Discarded));
            Assert.AreEqual(Provider.Created, Provider.Released);
        }

        #endregion Status checks

        #region Exceptions

        [Test]
        public void HidingHandlerThrows_AbortsAndScreenGetsFinalStatus([Values] GroupKind kind)
        {
            var group = AddGroup(kind);
            var screen = Show<StatusA>(group);
            Log.Entries.Clear();
            StatusLog.Handler = change =>
            {
                if (change.Current == ScreenStatus.Hiding)
                    throw new InvalidOperationException("handler failed");
            };

            var exception = Assert.Throws<InvalidOperationException>(screen.Hide);

            Assert.AreEqual("handler failed", exception.Message);
            Assert.AreEqual(HiddenStatus(kind), screen.Status);
            // The hide callback is not called.
            Assert.IsEmpty(Log.Entries);
            Assert.IsTrue(group.IsIdle);
            Assert.AreEqual(Provider.Created, Provider.Released);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void FinalStatusHandlerThrows_RestOfOperationStillRuns()
        {
            var main = Manager.AddSlot();
            var queue = Manager.AddQueue(main);
            var a = main.SwitchTo<StatusA>();
            var events = new List<string>();
            main.AfterScreenShow += screen => events.Add($"{screen.GetType().Name}.AfterShow");
            main.AfterScreenHide += screen => events.Add($"{screen.GetType().Name}.AfterHide");
            StatusLog.Entries.Clear();
            StatusLog.Handler = change =>
            {
                if (change.Screen is StatusB && change.Current == ScreenStatus.Shown)
                    throw new InvalidOperationException("handler failed");
            };
            a.StatusChanged += change =>
            {
                if (change.Current == ScreenStatus.InHistory)
                    throw new InvalidOperationException("event handler failed");
            };

            var exception = Assert.Throws<InvalidOperationException>(() => main.SwitchTo<StatusB>());

            // The shown screen is notified first, so its handler's exception is the first one.
            Assert.AreEqual("handler failed", exception.Message);
            Assert.AreEqual(ScreenStatus.InHistory, a.Status);
            Assert.AreEqual(ScreenStatus.Shown, main.Current.Status);
            CollectionAssert.Contains(StatusLog.Callbacks, "StatusA:Hiding>InHistory");
            CollectionAssert.AreEqual(new[] { "StatusB.AfterShow", "StatusA.AfterHide" }, events);

            // The queue shows its next screen once the slot is empty, after the throwing handler.
            events.Clear();
            StatusLog.Handler = change =>
            {
                if (change.Screen is not StatusB)
                    return;
                if (change.Current == ScreenStatus.Hiding)
                    // The slot is busy, so the screen waits in the queue.
                    queue.Enqueue<StatusC>();
                else if (change.Current == ScreenStatus.InHistory)
                    throw new InvalidOperationException("hidden handler failed");
            };

            exception = Assert.Throws<InvalidOperationException>(main.Hide);

            Assert.AreEqual("hidden handler failed", exception.Message);
            CollectionAssert.AreEqual(new[] { "StatusB.AfterHide", "StatusC.AfterShow" }, events);
            Assert.IsInstanceOf<StatusC>(main.Current);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void CallbackFailure_TakesPriorityOverStatusHandler()
        {
            var main = Manager.AddSlot();
            var failures = new List<ScreenCallbackFailure>();
            main.ScreenCallbackFailed += failures.Add;
            Log.Faults.Add("StatusA.Show");
            StatusLog.Handler = change =>
            {
                if (change.Current == ScreenStatus.Shown)
                    throw new InvalidOperationException("handler failed");
            };

            var exception = Assert.Throws<InvalidOperationException>(() => main.SwitchTo<StatusA>());

            Assert.AreEqual("StatusA.Show failed.", exception.Message);
            Assert.AreEqual(1, failures.Count);
            Assert.AreEqual(ScreenStatus.Shown, failures[0].Screen.Status);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void Destroy_HistoryHandlerThrows_RethrownAndGroupDestroyed()
        {
            var main = Manager.AddSlot();
            var a = main.SwitchTo<StatusA>();
            var b = main.SwitchTo<StatusB>();
            StatusLog.Handler = change =>
            {
                if (change.Previous == ScreenStatus.InHistory)
                    throw new InvalidOperationException("handler failed");
            };

            var exception = Assert.Throws<InvalidOperationException>(main.Destroy);

            Assert.AreEqual("handler failed", exception.Message);
            CollectionAssert.DoesNotContain(Manager.Groups, main);
            Assert.AreEqual(ScreenStatus.Discarded, a.Status);
            Assert.AreEqual(ScreenStatus.Discarded, b.Status);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void Destroy_HideFailureTakesPriorityOverHistoryHandler()
        {
            var main = Manager.AddSlot();
            var a = main.SwitchTo<StatusA>();
            var b = main.SwitchTo<StatusB>();
            StatusLog.Handler = change =>
            {
                if (change.Current == ScreenStatus.Hiding)
                    throw new InvalidOperationException("hiding failed");
                if (change.Previous == ScreenStatus.InHistory)
                    throw new InvalidOperationException("history failed");
            };

            var exception = Assert.Throws<InvalidOperationException>(main.Destroy);

            Assert.AreEqual("hiding failed", exception.Message);
            CollectionAssert.DoesNotContain(Manager.Groups, main);
            Assert.AreEqual(ScreenStatus.Discarded, a.Status);
            Assert.AreEqual(ScreenStatus.Discarded, b.Status);
            LogAssert.NoUnexpectedReceived();
        }

        #endregion Exceptions

        #region Helpers

        private ScreenGroup<Screen> AddGroup(GroupKind kind) => kind switch
        {
            GroupKind.Slot => Manager.AddSlot(),
            GroupKind.Stack => Manager.AddStack(),
            GroupKind.Set => Manager.AddSet(),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        private static T Show<T>(ScreenGroup<Screen> group) where T : Screen, new() => group switch
        {
            SlotGroup<Screen> slot => slot.SwitchTo<T>(),
            StackGroup<Screen> stack => stack.Push<T>(),
            SetGroup<Screen> set => set.Show<T>(),
            _ => throw new ArgumentOutOfRangeException(nameof(group))
        };

        /// <summary>
        /// The status of a screen hidden with <see cref="Screen.Hide"/>: a slot keeps it in its history.
        /// </summary>
        private static ScreenStatus HiddenStatus(GroupKind kind) =>
            kind == GroupKind.Slot ? ScreenStatus.InHistory : ScreenStatus.Discarded;

        private static Exception Catch(Action action)
        {
            try
            {
                action();
                return null;
            }
            catch (Exception exception)
            {
                return exception;
            }
        }

        #endregion Helpers
    }
}
