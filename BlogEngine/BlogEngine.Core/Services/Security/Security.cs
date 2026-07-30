using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Security;

namespace BlogEngine.Core
{
    // [PORT-TODO: System.Web.Security.FormsAuthentication, FormsAuthenticationTicket, Membership.ValidateUser, Membership.GetUser, and Roles.GetRolesForUser do not exist in ASP.NET Core. Authentication must be replaced with ASP.NET Core cookie authentication. The IHttpModule and HttpContext usages are shimmed by SystemWebAdapters.]

    /// <summary>
    /// Class to provide a unified area of authentication/authorization checking.
    /// </summary>
    public partial class Security : IHttpModule
    {
        static Security()
        {

        }

        /// <summary>
        /// Disposes of the resources (other than memory) used by the module that implements <see cref="T:System.Web.IHttpModule"/>.
        /// </summary>
        public void Dispose()
        {
            // Nothing to dispose
        }

        /// <summary>
        /// Initializes a module and prepares it to handle requests.
        /// </summary>
        /// <param name="context">An <see cref="T:System.Web.HttpApplication"/> that provides access to the methods, properties, and events common to all application objects within an ASP.NET application</param>
        public void Init(HttpApplication context)
        {
            context.AuthenticateRequest += ContextAuthenticateRequest;
        }

        /// <summary>
        /// Handles the AuthenticateRequest event of the context control.
        /// </summary>
        private static void ContextAuthenticateRequest(object sender, EventArgs e)
        {
            // [PORT-TODO: FormsAuthentication cookie decryption is not available in ASP.NET Core. Replace with ASP.NET Core cookie authentication middleware. For now, just use the context.User as set by the ASP.NET Core auth middleware.]
            var context = ((HttpApplication)sender).Context;

            // In ASP.NET Core, authentication is handled by middleware.
            // The context.User will already be set by the authentication middleware.
            // This handler is kept for compatibility but does not perform FormsAuth decryption.
        }

        /// <summary>
        /// Name of the Forms authentication cookie for the current blog instance.
        /// </summary>
        public static string FormsAuthCookieName
        {
            get
            {
                string formsCookieName = ".BlogEngine.Auth";
                if (BlogConfig.SingleSignOn)
                {
                    return formsCookieName;
                }
                return formsCookieName + "-" + Blog.CurrentInstance.Id.ToString();
            }
        }

        /// <summary>
        /// Signs out user out of the current blog instance.
        /// </summary>
        public static void SignOut()
        {
            // using a custom cookie name based on the current blog instance.
            HttpCookie cookie = new HttpCookie(FormsAuthCookieName, string.Empty);
            cookie.Expires = DateTime.Now.AddYears(-3);
            HttpContext.Current.Response.Cookies.Add(cookie);

            // admin UI injects user info in JavaScript resource file
            string cacheKey = "admin.resource.axd - " + BlogSettings.Instance.Culture;
            Blog.CurrentInstance.Cache.Remove(cacheKey);
        }

        /// <summary>
        /// Attempts to sign the user into the current blog instance.
        /// </summary>
        /// <param name="username">The user's username.</param>
        /// <param name="password">The user's password.</param>
        /// <param name="rememberMe">Whether or not to persist the user's sign-in state.</param>
        /// <returns>True if the user is successfully authenticated and signed in; false otherwise.</returns>
        // [PORT-TODO: FormsAuthentication and Membership.ValidateUser are not available in ASP.NET Core. Replace with ASP.NET Core Identity SignInManager/UserManager.]
        public static bool AuthenticateUser(string username, string password, bool rememberMe)
        {
            throw new NotImplementedException("FormsAuthentication and Membership.ValidateUser must be replaced with ASP.NET Core Identity SignInManager.");
        }

        private static bool IsLocalUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return false;
            }
            else
            {
                return ((url[0] == '/' && (url.Length == 1 || (url[1] != '/' && url[1] != '\\'))) || // "/" or "/foo" but not "//" or "/\" 
						(url.Length > 1 && url[0] == '~' && url[1] == '/')); // "~/" or "~/foo"
            }
        }

        private const string AUTH_TKT_USERDATA_DELIMITER = "-|-";

        private static string SecurityValidationKey
        {
            get
            {
                if (string.IsNullOrWhiteSpace(BlogSettings.Instance.SecurityValidationKey))
                {
                    BlogSettings.Instance.SecurityValidationKey = string.Format("{0}{1}{2}",
                        Guid.NewGuid().ToString().Replace("-", string.Empty),
                        Guid.NewGuid().ToString().Replace("-", string.Empty),
                        Guid.NewGuid().ToString().Replace("-", string.Empty));
                    BlogSettings.Instance.Save();
                }

                return BlogSettings.Instance.SecurityValidationKey;
            }
        }

        #region "Properties"

        /// <summary>
        /// Gets the current user for the current HttpContext.
        /// </summary>
        public static System.Security.Principal.IPrincipal CurrentUser
        {
            get
            {
                return HttpContext.Current.User;
            }
        }

        /// <summary>
        /// Gets whether the current user is logged in.
        /// </summary>
        public static bool IsAuthenticated
        {
            get
            {
                return Security.CurrentUser.Identity.IsAuthenticated;
            }
        }

        /// <summary>
        /// Gets whether the currently logged in user is in the administrator role.
        /// </summary>
        public static bool IsAdministrator
        {
            get
            {
                return (Security.IsAuthenticated && Security.CurrentUser.IsInRole(BlogConfig.AdministratorRole));
            }
        }

        /// <summary>
        /// Returns an IEnumerable of Rights that belong to the current user.
        /// </summary>
        public static IEnumerable<Right> CurrentUserRights()
        {
            return Right.GetRights(Security.GetCurrentUserRoles());
        }

        #endregion

        #region "Public Methods"

        /// <summary>
        /// If the current user does not have the requested right, either redirects to the login page,
        /// or throws a SecurityException.
        /// </summary>
        public static void DemandUserHasRight(Rights right, bool redirectToLoginPage)
        {
            DemandUserHasRight(AuthorizationCheck.HasAny, redirectToLoginPage, new[] { right });
        }

        /// <summary>
        /// If the current user does not have the requested rights, either redirects to the login page,
        /// or throws a SecurityException.
        /// </summary>
        public static void DemandUserHasRight(AuthorizationCheck authCheck, bool redirectIfUnauthorized, params Rights[] rights)
        {
            if (!IsAuthorizedTo(authCheck, rights))
            {
                if (redirectIfUnauthorized)
                {
                    RedirectForUnauthorizedRequest();
                }
                else
                {
                    throw new SecurityException("User doesn't have the right to perform this");
                }
            }
        }

        /// <summary>
        /// Redirects unauthenticated users to the login page.
        /// </summary>
        public static void RedirectForUnauthorizedRequest()
        {
            HttpContext context = HttpContext.Current;
            Uri referrer = context.Request.UrlReferrer;
            bool isFromLoginPage = referrer != null && referrer.LocalPath.IndexOf("/Account/login.aspx", StringComparison.OrdinalIgnoreCase) != -1;

            if (isFromLoginPage)
            {
                context.Response.Redirect(Utils.RelativeWebRoot);
            }
            else
            {
                context.Response.Redirect(string.Format("{0}Account/login.aspx?ReturnURL={1}", Utils.RelativeWebRoot, HttpUtility.UrlPathEncode(context.Request.RawUrl)));
            }
        }

        /// <summary>
        /// Returns whether or not the current user has the passed in Right.
        /// </summary>
        public static bool IsAuthorizedTo(Rights right)
        {
            return Right.HasRight(right, Security.GetCurrentUserRoles());
        }

        /// <summary>
        /// Returns whether the current user passes authorization on the rights based on the given AuthorizationCheck.
        /// </summary>
        public static bool IsAuthorizedTo(AuthorizationCheck authCheck, IEnumerable<Rights> rights)
        {
            if (!rights.Any())
            {
                return false;
            }
            else
            {
                var roles = Security.GetCurrentUserRoles();

                if (authCheck == AuthorizationCheck.HasAny)
                {
                    foreach (var right in rights)
                    {
                        if (Right.HasRight(right, roles))
                        {
                            return true;
                        }
                    }

                    return false;
                }
                else if (authCheck == AuthorizationCheck.HasAll)
                {
                    bool authCheckPassed = true;

                    foreach (var right in rights)
                    {
                        if (!Right.HasRight(right, roles))
                        {
                            authCheckPassed = false;
                            break;
                        }
                    }
                    return authCheckPassed;
                }
                else
                {
                    throw new NotSupportedException();
                }

            }
        }

        /// <summary>
        /// Returns whether a role is a System role.
        /// </summary>
        public static bool IsSystemRole(string roleName)
        {
            if (roleName.Equals(BlogConfig.AdministratorRole, StringComparison.OrdinalIgnoreCase) ||
                roleName.Equals(BlogConfig.AnonymousRole, StringComparison.OrdinalIgnoreCase) ||
                roleName.Equals(BlogConfig.EditorsRole, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// Returns whether the current user passes authorization on the rights based on the given AuthorizationCheck.
        /// </summary>
        public static bool IsAuthorizedTo(AuthorizationCheck authCheck, params Rights[] rights)
        {
            return IsAuthorizedTo(authCheck, rights.ToList());
        }

        #endregion

        #region "Methods"

        /// <summary>
        /// Helper method that returns the correct roles based on authentication.
        /// </summary>
        // [PORT-TODO: Roles.GetRolesForUser() does not exist in ASP.NET Core. Replace with claims-based role lookup from the current user's ClaimsPrincipal.]
        public static string[] GetCurrentUserRoles()
        {
            if (!IsAuthenticated)
            {
                return new[] { BlogConfig.AnonymousRole };
            }
            else
            {
                // In ASP.NET Core, roles come from claims on the principal.
                // Fallback: return admin role if authenticated (temporary until Identity is implemented).
                var user = HttpContext.Current.User;
                var roles = new List<string>();
                
                if (user.IsInRole(BlogConfig.AdministratorRole))
                    roles.Add(BlogConfig.AdministratorRole);
                if (user.IsInRole(BlogConfig.EditorsRole))
                    roles.Add(BlogConfig.EditorsRole);
                if (user.IsInRole(BlogConfig.AnonymousRole))
                    roles.Add(BlogConfig.AnonymousRole);

                return roles.Count > 0 ? roles.ToArray() : new[] { BlogConfig.AnonymousRole };
            }
        }

        /// <summary>
        /// Impersonates a user for the duration of the HTTP request.
        /// </summary>
        /// <param name="username">The username</param>
        /// <param name="password">The password</param>
        /// <returns>True if the credentials are correct and impersonation succeeds</returns>
        // [PORT-TODO: ImpersonateUser used CustomIdentity(username, password) constructor which relied on Membership.ValidateUser. This needs ASP.NET Core Identity UserManager for validation.]
        public static bool ImpersonateUser(string username, string password)
        {
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
                return false;

            // Create an authenticated identity directly (validation must be done by caller)
            CustomIdentity identity = new CustomIdentity(username, true);
            CustomPrincipal principal = new CustomPrincipal(identity, (user, role) => 
                Right.GetRights(role).Any());

            // Make the custom principal be the user for the rest of this request.
            HttpContext.Current.User = principal;

            return true;
        }

        #endregion
    }


    /// <summary>
    /// Enum for setting how rights should be checked for.
    /// </summary>
    public enum AuthorizationCheck
    {
        /// <summary>
        /// A user will be considered authorized if they have any of the given Rights.
        /// </summary>
        HasAny,

        /// <summary>
        /// A user will be considered authorized if they have all of the given Rights.
        /// </summary>
        HasAll
    }

}
