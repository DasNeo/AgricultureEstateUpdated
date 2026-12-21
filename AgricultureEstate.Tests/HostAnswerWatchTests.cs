using System;
using AgricultureEstate.Application.Multiplayer;
using Xunit;

namespace AgricultureEstate.Tests
{
    public class HostAnswerWatchTests
    {
        private static readonly DateTime Start = new DateTime(2026, 12, 21, 12, 0, 0, DateTimeKind.Utc);

        [Fact]
        public void IsNotSilentBeforeAnyRequest()
        {
            var watch = new HostAnswerWatch();

            Assert.False(watch.IsHostSilent(Start + TimeSpan.FromMinutes(10)));
        }

        [Fact]
        public void IsNotSilentWhileTheTimeoutRuns()
        {
            var watch = new HostAnswerWatch();
            watch.RequestSent(Start);

            Assert.False(watch.IsHostSilent(Start + HostAnswerWatch.Timeout - TimeSpan.FromMilliseconds(1)));
        }

        [Fact]
        public void IsSilentWhenTheFirstRequestStaysUnanswered()
        {
            var watch = new HostAnswerWatch();
            watch.RequestSent(Start);
            watch.RequestSent(Start + TimeSpan.FromSeconds(4));

            Assert.True(watch.IsHostSilent(Start + HostAnswerWatch.Timeout));
        }

        [Fact]
        public void AnAnswerEndsTheSilenceForGood()
        {
            var watch = new HostAnswerWatch();
            watch.RequestSent(Start);
            watch.AnswerReceived();
            watch.RequestSent(Start + TimeSpan.FromMinutes(1));

            Assert.True(watch.HasAnswered);
            Assert.False(watch.IsHostSilent(Start + TimeSpan.FromMinutes(10)));
        }

        [Fact]
        public void ResetStartsOver()
        {
            var watch = new HostAnswerWatch();
            watch.RequestSent(Start);
            watch.AnswerReceived();
            watch.Reset();
            watch.RequestSent(Start + TimeSpan.FromMinutes(1));

            Assert.False(watch.HasAnswered);
            Assert.True(watch.IsHostSilent(Start + TimeSpan.FromMinutes(1) + HostAnswerWatch.Timeout));
        }
    }
}
