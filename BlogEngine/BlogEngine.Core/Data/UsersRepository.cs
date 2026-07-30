using BlogEngine.Core.Data.Contracts;
using BlogEngine.Core.Data.Models;
using Profile = BlogEngine.Core.Data.Models.Profile;
using System;
using System.Collections.Generic;
using System.Linq;
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

using System.Linq.Dynamic.Core;

namespace BlogEngine.Core.Data
{
    // [PORT-TODO: System.Web.Security.Membership and System.Web.Security.Roles do not exist in ASP.NET Core. All user/role management operations must be replaced with ASP.NET Core Identity UserManager/RoleManager injected via DI.]

    /// <summary>
    /// Users repository
    /// </summary>
    public class UsersRepository : IUsersRepository
    {
        /// <summary>
        /// Post list
        /// </summary>
        /// <param name = "filter">Filter expression</param>
        /// <param name = "order">Order expression</param>
        /// <param name = "skip">Records to skip</param>
        /// <param name = "take">Records to take</param>
        /// <returns>List of users</returns>
        public IEnumerable<BlogUser> Find(int take = 10, int skip = 0, string filter = "", string order = "")
        {
            if (!Security.IsAuthorizedTo(Rights.AccessAdminPages))
                throw new UnauthorizedAccessException();

            // [PORT-TODO: Membership.Provider.GetAllUsers() needs ASP.NET Core Identity UserManager replacement.]
            throw new NotImplementedException("Membership.Provider.GetAllUsers() must be replaced with ASP.NET Core Identity UserManager.");
        }

        /// <summary>
        /// Get single post
        /// </summary>
        /// <param name = "id">User id</param>
        /// <returns>User object</returns>
        public BlogUser FindById(string id)
        {
            if (!Security.IsAuthorizedTo(Rights.AccessAdminPages))
                throw new UnauthorizedAccessException();

            // [PORT-TODO: Membership.Provider.GetAllUsers() needs ASP.NET Core Identity UserManager replacement.]
            throw new NotImplementedException("Membership.Provider.GetAllUsers() must be replaced with ASP.NET Core Identity UserManager.");
        }

        /// <summary>
        /// Add new user
        /// </summary>
        /// <param name = "user">Blog user</param>
        /// <returns>Saved user</returns>
        public BlogUser Add(BlogUser user)
        {
            if (!Security.IsAuthorizedTo(Rights.CreateNewUsers))
                throw new UnauthorizedAccessException();
            if (user == null || string.IsNullOrEmpty(user.UserName) || string.IsNullOrEmpty(user.Email) || string.IsNullOrEmpty(user.Password))
            {
                throw new ApplicationException("Error adding new user; Missing required fields");
            }

            if (!Security.IsAuthorizedTo(Rights.CreateNewUsers))
                throw new UnauthorizedAccessException();
            if (user.UserName.Contains("/") || user.UserName.Contains(@"\"))
                throw new ApplicationException("Error adding new user; Invalid character detected in UserName");

            // [PORT-TODO: Membership.CreateUser() needs ASP.NET Core Identity UserManager.CreateAsync() replacement.]
            throw new NotImplementedException("Membership.CreateUser() must be replaced with ASP.NET Core Identity UserManager.CreateAsync().");
        }

        /// <summary>
        /// Update user
        /// </summary>
        /// <param name = "user">User to update</param>
        /// <returns>True on success</returns>
        public bool Update(BlogUser user)
        {
            if (!Security.IsAuthorizedTo(Rights.EditOwnUser))
                throw new UnauthorizedAccessException();
            if (user == null || string.IsNullOrEmpty(user.UserName) || string.IsNullOrEmpty(user.Email))
                throw new ApplicationException("Error adding new user; Missing required fields");

            // [PORT-TODO: Membership.GetUser(), Membership.UpdateUser(), and user.ChangePassword() need ASP.NET Core Identity UserManager replacement.]
            throw new NotImplementedException("Membership user operations must be replaced with ASP.NET Core Identity UserManager.");
        }

        /// <summary>
        /// Save user profile
        /// </summary>
        /// <param name = "user">Blog user</param>
        /// <returns>True on success</returns>
        public bool SaveProfile(BlogUser user)
        {
            if (Self(user.UserName) && !Security.IsAuthorizedTo(Rights.EditOwnUser))
                throw new UnauthorizedAccessException();
            if (!Self(user.UserName) && !Security.IsAuthorizedTo(Rights.EditOtherUsers))
                throw new UnauthorizedAccessException();
            return UpdateUserProfile(user);
        }

        /// <summary>
        /// Delete user
        /// </summary>
        /// <param name = "id">User ID</param>
        /// <returns>True on success</returns>
        public bool Remove(string id)
        {
            if (string.IsNullOrEmpty(id))
                return false;
            if (Self(id) && !Security.IsAuthorizedTo(Rights.DeleteUserSelf))
                throw new UnauthorizedAccessException();
            else if (!Self(id) && !Security.IsAuthorizedTo(Rights.DeleteUsersOtherThanSelf))
                throw new UnauthorizedAccessException();

            // [PORT-TODO: Membership.GetAllUsers(), Roles.GetRolesForUser(), Roles.RemoveUsersFromRoles(), and Membership.DeleteUser() need ASP.NET Core Identity UserManager/RoleManager replacement.]
            throw new NotImplementedException("User deletion must be replaced with ASP.NET Core Identity UserManager/RoleManager.");
        }

#region Private methods
        static BlogEngine.Core.Data.Models.Profile GetProfile(string id)
        {
            if (!String.IsNullOrWhiteSpace(id))
            {
                var pf = AuthorProfile.GetProfile(id);
                if (pf == null)
                {
                    pf = new AuthorProfile(id);
                    pf.Birthday = DateTime.Parse("01/01/1900");
                    pf.DisplayName = id;
                    pf.EmailAddress = Utils.GetUserEmail(id);
                    pf.FirstName = id;
                    pf.Private = true;
                    pf.Save();
                }

                return new BlogEngine.Core.Data.Models.Profile
                {
                    AboutMe = string.IsNullOrEmpty(pf.AboutMe) ? "" : pf.AboutMe,
                    Birthday = pf.Birthday.ToShortDateString(),
                    CityTown = string.IsNullOrEmpty(pf.CityTown) ? "" : pf.CityTown,
                    Country = string.IsNullOrEmpty(pf.Country) ? "" : pf.Country,
                    DisplayName = pf.DisplayName,
                    EmailAddress = pf.EmailAddress,
                    PhoneFax = string.IsNullOrEmpty(pf.PhoneFax) ? "" : pf.PhoneFax,
                    FirstName = string.IsNullOrEmpty(pf.FirstName) ? "" : pf.FirstName,
                    Private = pf.Private,
                    LastName = string.IsNullOrEmpty(pf.LastName) ? "" : pf.LastName,
                    MiddleName = string.IsNullOrEmpty(pf.MiddleName) ? "" : pf.MiddleName,
                    PhoneMobile = string.IsNullOrEmpty(pf.PhoneMobile) ? "" : pf.PhoneMobile,
                    PhoneMain = string.IsNullOrEmpty(pf.PhoneMain) ? "" : pf.PhoneMain,
                    PhotoUrl = string.IsNullOrEmpty(pf.PhotoUrl) ? "" : pf.PhotoUrl.Replace("\"", ""),
                    RegionState = string.IsNullOrEmpty(pf.RegionState) ? "" : pf.RegionState
                };
            }

            return null;
        }

        // [PORT-TODO: GetRoles() used Roles.GetAllRoles() and Roles.IsUserInRole() which need ASP.NET Core Identity RoleManager/UserManager replacement.]
        static List<RoleItem> GetRoles(string id)
        {
            return new List<RoleItem>();
        }

        static bool UpdateUserProfile(BlogUser user)
        {
            if (user == null || string.IsNullOrEmpty(user.UserName))
                return false;
            var pf = AuthorProfile.GetProfile(user.UserName) ?? new AuthorProfile(user.UserName);
            try
            {
                pf.DisplayName = user.Profile.DisplayName;
                pf.FirstName = user.Profile.FirstName;
                pf.MiddleName = user.Profile.MiddleName;
                pf.LastName = user.Profile.LastName;
                pf.EmailAddress = user.Email; // user.Profile.EmailAddress;
                DateTime date;
                if (user.Profile.Birthday.Length == 0)
                    user.Profile.Birthday = "1/1/1001";
                if (DateTime.TryParse(user.Profile.Birthday, out date))
                    pf.Birthday = date;
                pf.PhotoUrl = user.Profile.PhotoUrl.Replace("\"", "");
                pf.Private = user.Profile.Private;
                pf.PhoneMobile = user.Profile.PhoneMobile;
                pf.PhoneMain = user.Profile.PhoneMain;
                pf.PhoneFax = user.Profile.PhoneFax;
                pf.CityTown = user.Profile.CityTown;
                pf.RegionState = user.Profile.RegionState;
                pf.Country = user.Profile.Country;
                pf.AboutMe = user.Profile.AboutMe;
                pf.Save();
                UpdateProfileImage(pf);
            }
            catch (Exception ex)
            {
                Utils.Log("Error editing profile", ex);
                return false;
            }

            return true;
        }

        // [PORT-TODO: UpdateUserRoles() used Roles.GetRolesForUser(), Roles.RemoveUserFromRoles(), and Roles.AddUsersToRoles() which need ASP.NET Core Identity RoleManager/UserManager replacement.]
        static bool UpdateUserRoles(BlogUser user)
        {
            throw new NotImplementedException("Roles operations must be replaced with ASP.NET Core Identity RoleManager/UserManager.");
        }

        static void UpdateProfileImage(AuthorProfile profile)
        {
            var dir = BlogEngine.Core.Providers.BlogService.GetDirectory("/avatars");
            if (string.IsNullOrEmpty(profile.PhotoUrl))
            {
                foreach (var f in dir.Files)
                {
                    var dot = f.Name.IndexOf(".");
                    var img = dot > 0 ? f.Name.Substring(0, dot) : f.Name;
                    if (profile.UserName == img)
                    {
                        f.Delete();
                    }
                }
            }
            else
            {
                foreach (var f in dir.Files)
                {
                    var dot = f.Name.IndexOf(".");
                    var img = dot > 0 ? f.Name.Substring(0, dot) : f.Name;
                    // delete old profile image saved with different name
                    // for example was admin.jpg and now admin.png
                    if (profile.UserName == img && f.Name != profile.PhotoUrl.Replace("\"", ""))
                    {
                        f.Delete();
                    }
                }
            }
        }

        bool Self(string id)
        {
            return id.Equals(Security.CurrentUser.Identity.Name, StringComparison.OrdinalIgnoreCase);
        }
#endregion
    }
}
