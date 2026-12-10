using System;
using PluginManager.App;
using Xunit;

namespace PluginManager.Tests.App
{
    public class BackgroundScheduleTests
    {
        private static readonly DateTime Start = new DateTime(2026, 12, 10, 8, 0, 0, DateTimeKind.Utc);

        [Fact]
        public void Constants_MatchTheDesign()
        {
            Assert.Equal(TimeSpan.FromMinutes(1), BackgroundSchedule.FirstDelay);
            Assert.Equal(TimeSpan.FromHours(6), BackgroundSchedule.Interval);
            Assert.Equal(TimeSpan.FromMinutes(1), BackgroundSchedule.Poll);
        }

        [Fact]
        public void RetryAfterAFailedCheck_FifteenMinutes()
        {
            Assert.Equal(TimeSpan.FromMinutes(15), BackgroundSchedule.RetryDelay);
            DateTime last = Start.AddMinutes(1);
            Assert.False(BackgroundSchedule.IsDue(Start, last, last.AddMinutes(14).AddSeconds(59), BackgroundSchedule.RetryDelay));
            Assert.True(BackgroundSchedule.IsDue(Start, last, last.AddMinutes(15), BackgroundSchedule.RetryDelay));
        }

        [Fact]
        public void FirstCheck_OneMinuteAfterStart()
        {
            Assert.False(BackgroundSchedule.IsDue(Start, null, Start.AddSeconds(59)));
            Assert.True(BackgroundSchedule.IsDue(Start, null, Start.AddSeconds(60)));
        }

        [Fact]
        public void LaterChecks_EverySixHoursByWallClock()
        {
            DateTime last = Start.AddMinutes(1);
            Assert.False(BackgroundSchedule.IsDue(Start, last, last.AddHours(5).AddMinutes(59)));
            Assert.True(BackgroundSchedule.IsDue(Start, last, last.AddHours(6)));
        }

        [Fact]
        public void AfterDaysOfSleep_DueAtOnce()
        {
            DateTime last = Start.AddMinutes(1);
            Assert.True(BackgroundSchedule.IsDue(Start, last, last.AddDays(3)));
        }

        [Fact]
        public void ClockMovedBackwards_Due()
        {
            DateTime last = Start.AddHours(2);
            Assert.True(BackgroundSchedule.IsDue(Start, last, last.AddMinutes(-5)));
        }
    }
}
