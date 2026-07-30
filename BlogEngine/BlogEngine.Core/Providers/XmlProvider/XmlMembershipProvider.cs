namespace BlogEngine.Core.Providers
{
    using System;
    using System.Collections.Generic;
    using System.Collections.Specialized;
    using System.Configuration.Provider;
    using System.Globalization;
    using System.Linq;
    using System.Security.Permissions;
    using System.Web;
    using System.Web.Hosting;
    using System.Xml;
    using System.IO;

    // [PORT-TODO: System.Web.Security.MembershipProvider, MembershipUser, MembershipUserCollection, MembershipCreateStatus, and MembershipPasswordFormat do not exist in ASP.NET Core. This class must be rewritten as an ASP.NET Core Identity IUserStore<TUser> implementation. The XML data access logic is preserved for reference.]

    /// <summary>
    /// The xml membership provider — STUBBED for ASP.NET Core migration.
    /// This class previously inherited from System.Web.Security.MembershipProvider.
    /// </summary>
    public class XmlMembershipProvider
    {
        #region Constants and Fields

        /// <summary>
        /// The password format. 0 = Clear, 1 = Hashed
        /// </summary>
        private int passwordFormat;

        /// <summary>
        /// The users. Key: BlogId, Value: Dictionary of username -> user data
        /// </summary>
        private Dictionary<Guid, Dictionary<string, XmlMembershipUserData>> users;

        /// <summary>
        /// The xml file name.
        /// </summary>
        private string xmlFileName;

        #endregion

        #region Properties

        private string XmlFullyQualifiedPath
        {
            get
            {
                string location = Blog.CurrentInstance.StorageLocation;

                string fullyQualifiedPath =
                    HostingEnvironment.MapPath(
                        VirtualPathUtility.Combine(
                        VirtualPathUtility.AppendTrailingSlash(HttpRuntime.AppDomainAppVirtualPath), location + xmlFileName));

                return fullyQualifiedPath;
            }
        }

        /// <summary>
        /// Name of the provider (set during Initialize)
        /// </summary>
        public string Name { get; private set; }

        public bool EnablePasswordReset => false;
        public bool EnablePasswordRetrieval => false;
        public int MaxInvalidPasswordAttempts => 5;
        public int MinRequiredNonAlphanumericCharacters => 0;
        public int MinRequiredPasswordLength => 5;
        public bool RequiresQuestionAndAnswer => false;
        public bool RequiresUniqueEmail => false;

        #endregion

        #region Public Methods

        /// <summary>
        /// Processes a request to update the password for a membership user.
        /// </summary>
        public bool ChangePassword(string username, string oldPassword, string newPassword)
        {
            var doc = new XmlDocument();
            doc.Load(XmlFullyQualifiedPath);
            var nodes = doc.GetElementsByTagName("User");
            foreach (XmlNode node in nodes)
            {
                if (!node["UserName"].InnerText.Equals(username, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!this.CheckPassword(node["Password"].InnerText, oldPassword))
                {
                    continue;
                }
                
                string passwordPrep = this.passwordFormat == 1 ? Utils.HashPassword(newPassword) : newPassword;

                node["Password"].InnerText = passwordPrep;
                doc.Save(XmlFullyQualifiedPath);

                this.users = null;
                this.ReadMembershipDataStore();
                return true;
            }

            return false;
        }

        /// <summary>
        /// Removes a user from the membership data source.
        /// </summary>
        public bool DeleteUser(string username, bool deleteAllRelatedData)
        {
            this.ReadMembershipDataStore();

            var doc = new XmlDocument();
            doc.Load(XmlFullyQualifiedPath);

            foreach (var node in
                doc.GetElementsByTagName("User").Cast<XmlNode>().Where(node => node.ChildNodes[0].InnerText.Equals(username, StringComparison.OrdinalIgnoreCase)))
            {
                doc.SelectSingleNode("Users").RemoveChild(node);
                doc.Save(XmlFullyQualifiedPath);
                this.users[Blog.CurrentInstance.Id].Remove(username);
                return true;
            }

            return false;
        }

        /// <summary>
        /// Returns true if the username and password match an existing user.
        /// </summary>
        public bool ValidateUser(string username, string password)
        {
            var validated = false;
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                return false;
            }

            try
            {
                this.ReadMembershipDataStore();

                XmlMembershipUserData user;
                if (this.users[Blog.CurrentInstance.Id].TryGetValue(username, out user))
                {
                    validated = this.CheckPassword(user.Password, password);
                }

                return validated;
            }
            catch (Exception)
            {
                return validated;
            }
        }

        /// <summary>
        /// Resets a user's password to a new, automatically generated password.
        /// </summary>
        public string ResetPassword(string username, string answer)
        {
            var doc = new XmlDocument();
            doc.Load(XmlFullyQualifiedPath);
            var nodes = doc.GetElementsByTagName("User");
            var newPassword = Utils.RandomPassword();

            foreach (var node in
                nodes.Cast<XmlNode>().Where(
                    node =>
                    node["UserName"].InnerText.Equals(username, StringComparison.OrdinalIgnoreCase) &&
                    !string.IsNullOrEmpty(node["Password"].InnerText)))
            {
                string passwordPrep = this.passwordFormat == 1 ? Utils.HashPassword(newPassword) : newPassword;

                node["Password"].InnerText = passwordPrep;
                doc.Save(XmlFullyQualifiedPath);

                this.users = null;
                this.ReadMembershipDataStore();
                return newPassword;
            }

            return string.Empty;
        }

        /// <summary>
        /// Initializes the provider.
        /// </summary>
        public virtual void Initialize(string name, NameValueCollection config)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            if (string.IsNullOrEmpty(name))
            {
                name = "XmlMembershipProvider";
            }

            if (string.IsNullOrEmpty(config["description"]))
            {
                config.Remove("description");
                config.Add("description", "XML membership provider");
            }

            this.Name = name;

            var filename = config["xmlFileName"];

            if (string.IsNullOrEmpty(filename))
            {
                filename = "users.xml";
            }
            else
            {
                if (!VirtualPathUtility.IsAppRelative(filename))
                {
                    throw new ArgumentException("xmlFileName must be app-relative");
                }
            }

            xmlFileName = filename;
            config.Remove("xmlFileName");

            var permission = new FileIOPermission(FileIOPermissionAccess.Write, this.XmlFullyQualifiedPath);
            permission.Demand();

            // Password Format
            if (config["passwordFormat"] == null)
            {
                config["passwordFormat"] = "Hashed";
                this.passwordFormat = 1; // Hashed
            }
            else if (string.Compare(config["passwordFormat"], "clear", true) == 0)
            {
                this.passwordFormat = 0; // Clear
            }
            else
            {
                this.passwordFormat = 1; // Hashed
            }

            config.Remove("passwordFormat");

            // Throw an exception if unrecognized attributes remain
            if (config.Count > 0)
            {
                var attr = config.GetKey(0);
                if (!string.IsNullOrEmpty(attr))
                {
                    throw new ProviderException($"Unrecognized attribute: {attr}");
                }
            }
        }

        /// <summary>
        /// Retrieves a username based on a matching email.
        /// </summary>
        public string GetUserNameByEmail(string email)
        {
            if (email == null)
            {
                throw new ArgumentNullException(nameof(email));
            }

            var doc = new XmlDocument();
            doc.Load(XmlFullyQualifiedPath);

            return doc.GetElementsByTagName("User").Cast<XmlNode>().Where(
                node => node.ChildNodes[2].InnerText.Equals(email.Trim(), StringComparison.OrdinalIgnoreCase)).Select(
                    node => node.ChildNodes[0].InnerText).FirstOrDefault();
        }

        #endregion

        #region Methods

        private bool CheckPassword(string storedPassword, string inputPassword)
        {
            var validated = false;
            if (storedPassword == string.Empty)
            {
                if (string.Compare(inputPassword, "admin", true) == 0)
                {
                    validated = true;
                }
            }
            else
            {
                if (this.passwordFormat == 1) // Hashed
                {
                    if (storedPassword == Utils.HashPassword(inputPassword))
                    {
                        validated = true;
                    }
                }
                else if (inputPassword == storedPassword)
                {
                    validated = true;
                }
            }

            return validated;
        }

        private void ReadMembershipDataStore()
        {
            lock (this)
            {
                if (this.users == null)
                {
                    this.users = new Dictionary<Guid, Dictionary<string, XmlMembershipUserData>>();
                }

                ReadFromFile(XmlFullyQualifiedPath, Blog.CurrentInstance.Id);

                if (Blog.CurrentInstance.IsSiteAggregation)
                {
                    foreach (Blog b in Blog.Blogs)
                    {
                        if (b.IsPrimary || b.IsDeleted || !b.IsActive)
                            continue;

                        string path = HostingEnvironment.MapPath(Path.Combine(Blog.CurrentInstance.StorageLocation, "blogs", b.Name, "users.xml"));

                        if (!File.Exists(path))
                        {
                            Utils.Log($"XmlMembershipProvider: can not read users from file \"{path}\"");
                        }

                        ReadFromFile(path, b.Id);
                    }
                }
            }
        }

        private void ReadFromFile(string fileName, Guid blogId)
        {
            if (!this.users.ContainsKey(blogId))
            {
                this.users[blogId] = new Dictionary<string, XmlMembershipUserData>(16, StringComparer.OrdinalIgnoreCase);
                var doc = new XmlDocument();
                doc.Load(fileName);
                var nodes = doc.GetElementsByTagName("User");

                foreach (XmlNode node in nodes)
                {
                    var userData = new XmlMembershipUserData
                    {
                        UserName = node["UserName"].InnerText,
                        Password = node["Password"].InnerText,
                        Email = node["Email"].InnerText,
                        LastLoginTime = DateTime.Parse(node["LastLoginTime"].InnerText, CultureInfo.InvariantCulture)
                    };

                    this.users[blogId][userData.UserName] = userData;
                }
            }
        }

        #endregion

        #region Inner Types

        /// <summary>
        /// Simple data class to hold user data (replaces MembershipUser)
        /// </summary>
        internal class XmlMembershipUserData
        {
            public string UserName { get; set; }
            public string Password { get; set; }
            public string Email { get; set; }
            public DateTime LastLoginTime { get; set; }
        }

        #endregion
    }
}
