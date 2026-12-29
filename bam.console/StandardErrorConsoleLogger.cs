using System.Text;
using Bam.Logging;

namespace Bam.Console
{
    /// <summary>
    /// A <see cref="ConsoleLogger"/> that routes <see cref="LogEventType.Error"/> and <see cref="LogEventType.Fatal"/>
    /// events to <see cref="System.Console.Error"/> while keeping informational and warning events on standard output.
    /// </summary>
    public class StandardErrorConsoleLogger : ConsoleLogger
    {
        /// <inheritdoc />
        public override void CommitLogEvent(LogEvent logEvent)
        {
            if (logEvent.Severity != LogEventType.Error && logEvent.Severity != LogEventType.Fatal)
            {
                base.CommitLogEvent(logEvent);
                return;
            }

            if (UseColors)
            {
                System.Console.ForegroundColor = logEvent.Severity == LogEventType.Fatal
                    ? ConsoleColor.Red
                    : ConsoleColor.Magenta;
            }

            string prefix = BuildTimePrefix(logEvent);
            System.Console.Error.WriteLine($"{prefix}{logEvent.Message}");
            System.Console.ResetColor();
        }

        private string BuildTimePrefix(LogEvent logEvent)
        {
            if (!ShowTime)
            {
                return string.Empty;
            }

            DateTime local = logEvent.Time.Kind == DateTimeKind.Utc
                ? logEvent.Time.ToLocalTime()
                : logEvent.Time;
            StringBuilder builder = new StringBuilder();
            builder.Append($"[Time({local} ms {local.Millisecond})]");
            return builder.ToString();
        }
    }
}
