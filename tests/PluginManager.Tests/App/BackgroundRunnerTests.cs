using System;
using System.Collections.Generic;
using PluginManager.App;
using Xunit;

namespace PluginManager.Tests.App
{
    public class BackgroundRunnerTests
    {
        private static readonly DateTime Start = new DateTime(2026, 12, 10, 8, 0, 0, DateTimeKind.Utc);

        // A fake clock: each wait moves time forward by the next scripted step (the poll when the script is
        // out of steps) and asks to stop once `waits` waits have happened.
        private class Script
        {
            public DateTime Now = Start;
            public int Waits;
            public int StopAfter;
            public Queue<TimeSpan> Steps = new Queue<TimeSpan>();
            public bool AutoUpdateOn = true;
            public Queue<BackgroundOutcome> CheckResults = new Queue<BackgroundOutcome>();
            public List<DateTime> Checks = new List<DateTime>();

            public BackgroundRunner Runner()
            {
                return new BackgroundRunner(
                    () => Now,
                    poll =>
                    {
                        Waits++;
                        if (Waits > StopAfter) return true;
                        Now += Steps.Count > 0 ? Steps.Dequeue() : poll;
                        return false;
                    },
                    () => AutoUpdateOn,
                    () =>
                    {
                        Checks.Add(Now);
                        return CheckResults.Count > 0 ? CheckResults.Dequeue() : BackgroundOutcome.Done;
                    });
            }
        }

        [Fact]
        public void Once_ChecksRightAwayExactlyOnce()
        {
            var s = new Script { StopAfter = 100 };
            Assert.Equal(0, s.Runner().Run(once: true));
            Assert.Equal(new[] { Start }, s.Checks);
            Assert.Equal(0, s.Waits);
        }

        [Fact]
        public void Loop_FirstCheckAfterAMinute_ThenNotAgainSoon()
        {
            var s = new Script { StopAfter = 3 };
            s.Runner().Run(once: false);
            Assert.Equal(new[] { Start.AddMinutes(1) }, s.Checks);
        }

        [Fact]
        public void Loop_StopRequestedBeforeAnyCheck_ChecksNothing()
        {
            var s = new Script { StopAfter = 0 };
            Assert.Equal(0, s.Runner().Run(once: false));
            Assert.Empty(s.Checks);
        }

        [Fact]
        public void Loop_ExitsWhenAutomaticUpdatesAreOff()
        {
            var s = new Script { StopAfter = 100, AutoUpdateOn = false };
            Assert.Equal(0, s.Runner().Run(once: false));
            Assert.Empty(s.Checks);
            Assert.Equal(1, s.Waits);
        }

        [Fact]
        public void Loop_BusyCheckIsRetriedAtTheNextPoll()
        {
            var s = new Script { StopAfter = 3 };
            s.CheckResults.Enqueue(BackgroundOutcome.Busy);
            s.Runner().Run(once: false);
            Assert.Equal(new[] { Start.AddMinutes(1), Start.AddMinutes(2) }, s.Checks);
        }

        [Fact]
        public void Loop_FailedCheckIsRetriedAfterFifteenMinutes()
        {
            var s = new Script { StopAfter = 16 };
            s.CheckResults.Enqueue(BackgroundOutcome.Retry);
            s.Runner().Run(once: false);
            Assert.Equal(new[] { Start.AddMinutes(1), Start.AddMinutes(16) }, s.Checks);
        }

        [Fact]
        public void Loop_AfterSleepingSixHours_ChecksAgain()
        {
            var s = new Script { StopAfter = 2 };
            s.Steps.Enqueue(TimeSpan.FromMinutes(1));
            s.Steps.Enqueue(TimeSpan.FromHours(6));
            s.Runner().Run(once: false);
            Assert.Equal(new[] { Start.AddMinutes(1), Start.AddMinutes(1).AddHours(6) }, s.Checks);
        }
    }
}
