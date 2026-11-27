using System;
using System.Collections.Generic;

namespace Cmp40Hx.Core
{
    /// <summary>
    /// Reasons the Core can refuse something. The UI maps each code to a localized message,
    /// so Core never contains user-facing Vietnamese or English text.
    /// </summary>
    public enum ToolkitError
    {
        DriverFolderNotFound,
        DriverFolderHasNoInf,
        DriverFolderNoMatchingInf,
        DriverFolderMultipleMatches,
        GameInfMissing,
        GameModelNotInInf,
        GpuOpenGlMissing
    }

    public sealed class ToolkitException : Exception
    {
        public ToolkitException(ToolkitError error, string message, IList<string> details = null)
            : base(message)
        {
            Error = error;
            Details = details ?? new string[0];
        }

        public ToolkitError Error { get; private set; }

        /// <summary>Extra items for the message, for example the INF files found when there are several.</summary>
        public IList<string> Details { get; private set; }
    }
}
