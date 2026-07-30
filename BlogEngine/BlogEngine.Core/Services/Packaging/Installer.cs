using System;
using System.Web;
using BlogEngine.Core.Providers;
using BlogEngine.Core.Data.Services;

namespace BlogEngine.Core.Packaging
{
    /// <summary>
    /// Responsible for install/uninstall operations.
    /// [PORT-TODO] This class used NuGet.Core's PackageRepositoryFactory, PackageManager, etc.
    /// which do not exist in NuGet.Protocol. The package installation mechanism needs to be
    /// reimplemented using NuGet.Protocol's SourceRepository and PackageDownloader APIs.
    /// </summary>
    public static class Installer
    {
        /// <summary>
        /// Install package
        /// </summary>
        /// <param name="pkgId"></param>
        public static bool InstallPackage(string pkgId)
        {
            try
            {
                // if package already installed - uninstall it
                if (BlogService.InstalledFromGalleryPackages() != null)
                {
                    if(BlogService.InstalledFromGalleryPackages().Find(p => p.PackageId == pkgId) != null)
                    {
                        UninstallPackage(pkgId);
                    }
                }

                // [PORT-TODO] NuGet.Core's PackageManager/IPackageRepository API replaced.
                // Use NuGet.Protocol SourceRepository to download and extract packages.
                throw new NotImplementedException(
                    "Package installation requires NuGet.Protocol reimplementation. " +
                    "NuGet.Core's PackageRepositoryFactory/PackageManager are not available.");
            }
            catch (Exception ex)
            {
                Utils.Log("BlogEngine.Core.Packaging.Installer.InstallPackage(" + pkgId + ")", ex);
                UninstallPackage(pkgId);
                throw;
            }
        }

        /// <summary>
        /// Uninstall package
        /// </summary>
        /// <param name="pkgId"></param>
        /// <returns></returns>
        public static bool UninstallPackage(string pkgId)
        {
            try
            {
                FileSystem.UninstallPackage(pkgId);

                // remove packagefiles.xml and packages.xml (or DB records)
                BlogService.DeletePackage(pkgId);

                // reset cache
                Blog.CurrentInstance.Cache.Remove(Constants.CacheKey);

                Utils.Log($"Uninstalled package {pkgId} by {Security.CurrentUser.Identity.Name}");
            }
            catch (Exception ex)
            {
                Utils.Log($"Error uninstalling package {pkgId}: {ex.Message}");
                throw;
            }

            return true;
        }
    }
}
