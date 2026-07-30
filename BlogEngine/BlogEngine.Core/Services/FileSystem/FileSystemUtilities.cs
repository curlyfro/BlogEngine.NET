using BlogEngine.Core.Helpers;
using ICSharpCode.SharpZipLib.Zip;
using System.IO;
using BlogEngine.Core.Providers;
using System.Configuration;

namespace BlogEngine.Core.FileSystem
{
    /// <summary>
    /// Utility class for various FileSystem operations.
    /// </summary>
    public class FileSystemUtilities
    {
        /// <summary>
        /// Compresses a directory using Zip compression into a specified directory
        /// </summary>
        /// <param name="ArchiveOutputLocation">the output directory path (including file name)</param>
        /// <param name="ArchiveDirectory">the Directory object to be compressed</param>
        /// <remarks>
        /// is recursive
        /// </remarks>
        public void CompressDirectory(string ArchiveOutputLocation, Directory ArchiveDirectory)
        {
            using (ZipOutputStream zStream = new ZipOutputStream(System.IO.File.Create(ArchiveOutputLocation)))
            {
                foreach (var file in ArchiveDirectory.Files)
                {
                    ZipEntry fileEntry = new ZipEntry(file.FullPath);
                    zStream.PutNextEntry(fileEntry);
                    zStream.Write(file.FileContents, 0, file.FileContents.Length);
                }
                foreach (var directory in ArchiveDirectory.Directories)
                    ZipDirectory(ArchiveDirectory, directory, zStream);
                zStream.Finish();
                zStream.Close();
            }
        }

        /// <summary>
        /// Adds a directory to a specific ZipStream
        /// </summary>
        /// <param name="RootDirectory">the root directory</param>
        /// <param name="CurrentDirectory">the directory to push</param>
        /// <param name="zStream">stream to write to</param>
        /// <remarks>
        /// do not call this method directly, this method is designed be called in a recursive manor.
        /// </remarks>
        private void ZipDirectory(Directory RootDirectory, Directory CurrentDirectory, ZipOutputStream zStream)
        {
            foreach (var file in CurrentDirectory.Files)
            {
                ZipEntry fileEntry = new ZipEntry(file.FilePath);
                zStream.PutNextEntry(fileEntry);
                zStream.Write(file.FileContents, 0, file.FileContents.Length);
            }

            foreach (var subDirectory in CurrentDirectory.Directories)
                ZipDirectory(RootDirectory, subDirectory, zStream);
        }

        /// <summary>
        /// Dumps the file store provider to a zip file, clears the old file store, switches and reloads a new providers
        ///     clears the new file storage provider, then loads the new file store provider from the zip.
        /// </summary>
        /// <param name="NewProviderName">The name of the new provider</param>
        /// <param name="ArchiveOutputLocation">The output archive location.</param>
        /// <returns>bool if complete</returns>
        // [PORT-TODO: WebConfigurationManager.OpenWebConfiguration() does not exist in ASP.NET Core. Dynamically modifying web.config at runtime is not supported in ASP.NET Core. This method needs to be redesigned to use IConfiguration or appsettings.json modification.]
        public string DumpProvider(string NewProviderName, string ArchiveOutputLocation)
        {
            string Message = string.Empty;
            CompressDirectory(ArchiveOutputLocation, Blog.CurrentInstance.RootFileStore);
            try
            {
                BlogService.ClearFileSystem();
            }
            catch
            {
                Message = "Error while clearing the old file system provider, there may have been a lock on a file. You will have to manually clear the old file system. The update operation has bypassed clearing the old file storage, however will continue to import your data into your new file storage.<br/>";
            }

            // [PORT-TODO: WebConfigurationManager.OpenWebConfiguration and runtime web.config modification are not available in ASP.NET Core. Provider switching must be reimplemented using ASP.NET Core configuration patterns.]
            throw new System.NotImplementedException("DumpProvider requires WebConfigurationManager.OpenWebConfiguration which is not available in ASP.NET Core. Runtime provider switching must be redesigned.");
        }

        private void ExtractDirectory(string ArchiveOutputLocation)
        {
            using (ZipInputStream zStream = new ZipInputStream(System.IO.File.OpenRead(ArchiveOutputLocation)))
            {
                ZipEntry theEntry;
                while ((theEntry = zStream.GetNextEntry()) != null)
                {
                    var exDir = BlogService.GetDirectory(Path.GetDirectoryName(theEntry.Name).Replace(@"\","/"));
                    var exName = Path.GetFileName(theEntry.Name);
                    using (MemoryStream streamWriter = new MemoryStream())
                    {
                        int size = 2048;
                        byte[] data = new byte[2048];
                        while (true)
                        {
                            size = zStream.Read(data, 0, data.Length);
                            if (size > 0)
                                streamWriter.Write(data, 0, size);
                            else
                                break;

                        }
                        var arr = streamWriter.ToArray();
                        BlogService.UploadFile(arr,
                                               exName,
                                               exDir);
                    }

                }
            }
        }

        /// <summary>
        /// Retrieves the given provider from Web.config and attempts to instantiate it.
        /// </summary>
        /// <param name="ProviderName">The blog provider to instantiate.</param>
        /// <returns>A BlogProvider instance.</returns>
        public static BlogProvider CreateProvider(string ProviderName)
        {
            var section = (BlogProviderSection)ConfigurationManager.GetSection("BlogEngine/blogProvider");
            var _providers = new BlogProviderCollection();
            ProvidersHelper.InstantiateProviders(section.Providers, _providers, typeof(BlogProvider));
            return _providers[ProviderName];
        }

    }        
}
