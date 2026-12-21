using System;

namespace AgricultureEstate.Application.Multiplayer
{
    /// <summary>
    /// On a Coop guest: tells whether the host has ever answered an estate request, so the guest can tell
    /// "still waiting" from "the host never answers" (usually a host whose AgricultureEstate has no Coop support).
    /// </summary>
    public sealed class HostAnswerWatch
    {
        /// <summary>How long a guest waits for the host's first answer before calling the host silent.</summary>
        public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

        private DateTime? _waitingSinceUtc;

        /// <summary>Whether any answer from the host arrived since the last <see cref="Reset"/>.</summary>
        public bool HasAnswered { get; private set; }

        /// <summary>A request went out; starts the wait unless the host already answered or a wait runs.</summary>
        public void RequestSent(DateTime nowUtc)
        {
            if (!HasAnswered && _waitingSinceUtc == null)
                _waitingSinceUtc = nowUtc;
        }

        /// <summary>An answer from the host arrived.</summary>
        public void AnswerReceived()
        {
            HasAnswered = true;
            _waitingSinceUtc = null;
        }

        /// <summary>True when a request has gone unanswered for longer than <see cref="Timeout"/> and the host never answered.</summary>
        public bool IsHostSilent(DateTime nowUtc) =>
            !HasAnswered && _waitingSinceUtc is DateTime since && nowUtc - since >= Timeout;

        /// <summary>Forgets everything; called when a game starts.</summary>
        public void Reset()
        {
            HasAnswered = false;
            _waitingSinceUtc = null;
        }
    }
}
