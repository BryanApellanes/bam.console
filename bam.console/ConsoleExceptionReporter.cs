namespace Bam.Console
{
    /// <summary>
    /// Reports exceptions to the console using colored output for the message and stack trace.
    /// </summary>
    public class ConsoleExceptionReporter : IExceptionReporter
    {
        /// <summary>
        /// Prints the specified message and exception details to standard error in error colors.
        /// </summary>
        /// <param name="message">A descriptive message about the exception context.</param>
        /// <param name="exception">The exception to report.</param>
        public void ReportException(string message, Exception exception)
        {
            Message.PrintErrorLine(message, ConsoleColor.DarkRed);
            ReportException(exception);
        }

        /// <summary>
        /// Prints the exception message and stack trace to standard error in error colors.
        /// </summary>
        /// <param name="exception">The exception to report.</param>
        public void ReportException(Exception exception)
        {
            Message.PrintErrorLine(exception.Message, ConsoleColor.DarkRed);
            Message.PrintErrorLine(exception.GetStackTrace(), ConsoleColor.Magenta);
        }
    }
}
