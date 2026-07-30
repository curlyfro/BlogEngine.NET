using System;
using System.Collections.Generic;

namespace BlogEngine.Core.Packaging
{
    /// <summary>
    /// Minimal IPackage interface replacing NuGet.IPackage from legacy NuGet.Core.
    /// </summary>
    public interface IPackage
    {
        /// <summary>Gets the package ID.</summary>
        string Id { get; }

        /// <summary>Gets the package version.</summary>
        object Version { get; }

        /// <summary>Gets the package description.</summary>
        string Description { get; }

        /// <summary>Gets the package authors.</summary>
        IEnumerable<string> Authors { get; }

        /// <summary>Gets the project URL.</summary>
        Uri ProjectUrl { get; }

        /// <summary>Gets the icon URL.</summary>
        Uri IconUrl { get; }

        /// <summary>Gets the package title.</summary>
        string Title { get; }

        /// <summary>Gets whether this is the latest version.</summary>
        bool IsLatestVersion { get; }

        /// <summary>Gets the download count.</summary>
        int DownloadCount { get; }

        /// <summary>Gets the published date.</summary>
        DateTimeOffset? Published { get; }

        /// <summary>Gets the tags.</summary>
        string Tags { get; }
    }
}
