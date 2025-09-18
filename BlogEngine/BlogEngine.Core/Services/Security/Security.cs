using System;
using System.Collections.Generic;
using System.Linq;
using System.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http.Extensions;
using System.Threading.Tasks;
using System.Web;
using System.Security.Claims;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using HttpContext = System.Web.HttpContext;

// Adding compatibility classes for System.Web.Security
using System.Web.Security;

namespace BlogEngine.Core
{
    // Dummy MembershipUser class to replace System.Web.Security.MembershipUser
    public class MembershipUser
    {
        public string UserName { get; set; }
    }
}

// Compatibility class for Membership
namespace System.Web.Security
{
    public static class Membership
    {
        public static bool ValidateUser(string username, string password)
        {
            // Implementation depends on your authentication system
            // This is a placeholder that will always return false
            // You should replace this with your actual authentication logic
            return false;
        }

        public static BlogEngine.Core.MembershipUser GetUser()
        {
            // Return null for unauthenticated users
            if (HttpContext.Current?.User?.Identity == null || !HttpContext.Current.User.Identity.IsAuthenticated)
                return null;

            // Return a MembershipUser with the username for authenticated users
            return new BlogEngine.Core.MembershipUser
            {
                UserName = HttpContext.Current.User.Identity.Name
            };
        }
    }

    // Compatibility class for Roles
    public static class Roles
    {
        public static string[] GetRolesForUser()
        {
            // If the user is authenticated, extract roles from claims
            if (HttpContext.Current?.User?.Identity != null && HttpContext.Current.User.Identity.IsAuthenticated)
            {
                var claimsPrincipal = HttpContext.Current.User as System.Security.Claims.ClaimsPrincipal;
                if (claimsPrincipal != null)
                {
                    var roles = claimsPrincipal.Claims
                        .Where(c => c.Type == ClaimTypes.Role)
                        .Select(c => c.Value)
                        .ToArray();

                    if (roles.Length > 0)
                        return roles;
                }

                // If no roles found but user is authenticated, return a default role
                return new[] { "Users" };
            }

            // Return empty array for unauthenticated users
            return new string[0];
        }
    }
}


namespace BlogEngine.Core
{
    /// <summary>
    /// Class to provide a unified area of authentication/authorization checking.
    /// </summary>
    public partial class Security     {
        private RequestDelegate _next = null;

        static Security()
        {
            // Static initialization
        }

        /// <summary>
        /// Disposes of the resources (other than memory) used by the module that implements <see cref="T:System.Web.IHttpModule"/>.
        /// </summary>
        public void Dispose()
        {
            // Nothing to dispose
        }

        /* This method is used to register events.
        public void Init(HttpApplication context)
        {
            context.AuthenticateRequest += ContextAuthenticateRequest;
        } */
        /// <summary>
        /// Handles the AuthenticateRequest event of the context control.
        /// </summary>
        /// <param name="sender">
        /// The source of the event.
        /// </param>
        /// <param name="e">
        /// The <see cref="System.EventArgs"/> instance containing the event data.
        /// </param>
        private static void ContextAuthenticateRequest(HttpContext context)
        {
            // default to an empty/unauthenticated user to assign to context.User.
            CustomIdentity identity = new CustomIdentity(string.Empty, false);
            CustomPrincipal principal = new CustomPrincipal(identity);

            // FormsAuthCookieName is a custom cookie name based on the current instance.
            string authCookieValue = context.Request.Cookies[FormsAuthCookieName];
            if (authCookie != null)
            {
                Blog blog = Blog.CurrentInstance;

                AuthenticationTicket authTicket = null;
                try
                {
                    authTicket = DecryptAuthenticationTicket(authCookieValue);
                }
                catch (Exception ex)
                {
                    context.Response.Cookies.Delete(FormsAuthCookieName);
                    authTicket = null;

                    Utils.Log("Failed to decrypt the FormsAuthentication cookie.", ex);
                }

                if (authTicket != null)
                {
                    identity = new CustomIdentity(authTicket.Name, true);

                    if (!string.IsNullOrWhiteSpace(authTicket.UserData))
                    {
                        int delimiter = authTicket.UserData.IndexOf(AUTH_TKT_USERDATA_DELIMITER);
                        if (delimiter != -1)
                        {
                            // for extra security, make sure the data in UserData contains the SecurityValidationKey
                            // and current blog instance.  the current blog instance check would prevent a cookie name
                            // change for a forms auth cookie encrypted in the same application (different blog) as
                            // being valid for this blog instance.

                            string securityValidationKey = authTicket.UserData.Substring(0, delimiter).Trim();
                            string blogId = authTicket.UserData.Substring(delimiter + AUTH_TKT_USERDATA_DELIMITER.Length).Trim();

                            if (securityValidationKey.Equals(SecurityValidationKey, StringComparison.OrdinalIgnoreCase) &&
                                blogId.Equals(Blog.CurrentInstance.Id.ToString(), StringComparison.OrdinalIgnoreCase))
                            {
                                principal = new CustomPrincipal(identity);
                            }
                        }
                    }
                    else if (BlogConfig.SingleSignOn)
                    {
                        principal = new CustomPrincipal(identity);
                    }
                }
            }
            // In ASP.NET Core, User is ClaimsPrincipal type
            context.User = new System.Security.Claims.ClaimsPrincipal(identity);
        }

        /// <summary>
        /// Name of the authentication cookie for the current blog instance.
        /// </summary>
        public static string FormsAuthCookieName
        {
            get
            {
                string cookieName = CookieAuthenticationDefaults.CookiePrefix + "Cookies";
                if (BlogConfig.SingleSignOn)
                {
                    return cookieName;
                }
                return cookieName + "-" + Blog.CurrentInstance.Id.ToString();
            }
        }

        // Helper for cookie protection/unprotection
        private static IDataProtector GetDataProtector()
        {
            var services = new ServiceCollection();
            services.AddDataProtection()
                .SetApplicationName("BlogEngine");

            var serviceProvider = services.BuildServiceProvider();
            return serviceProvider.GetRequiredService<IDataProtectionProvider>()
                .CreateProtector("BlogEngine.Auth");
        }

        private static TicketDataFormat GetTicketDataFormat()
        {
            return new TicketDataFormat(GetDataProtector());
        }

        private static AuthenticationTicket DecryptAuthenticationTicket(string encryptedTicket)
        {
            if (string.IsNullOrEmpty(encryptedTicket))
                return null;

            return GetTicketDataFormat().Unprotect(encryptedTicket);
        }

        /// <summary>
        /// Signs out user out of the current blog instance.
        /// </summary>
        public static void SignOut()
        {
// using a custom cookie name based on the current blog instance.
            var cookieOptions = new CookieOptions
            {
                Expires = DateTime.Now.AddYears(-3)
            };
            var aspNetCoreContext = HttpContext.Current.Items["Microsoft.AspNetCore.Http.HttpContext"] as Microsoft.AspNetCore.Http.HttpContext;
            if (aspNetCoreContext != null)
            {
                aspNetCoreContext.Response.Cookies.Delete(FormsAuthCookieName);
            }
            else
            {
                // Fallback - use System.Web.HttpCookie
                var cookie = new System.Web.HttpCookie(FormsAuthCookieName, string.Empty)
                {
                    Expires = DateTime.Now.AddYears(-3)
                };
                HttpContext.Current.Response.Cookies.Add(cookie);
            }

            // admin UI injects user info in JavaScript resource file
            // so it can be used in Angular scripts. Clear cache on log off.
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
        public static bool AuthenticateUser(string username, string password, bool rememberMe)
        {
            string un = (username ?? string.Empty).Trim();
            string pw = (password ?? string.Empty).Trim();

            if (!string.IsNullOrWhiteSpace(un) && !string.IsNullOrWhiteSpace(pw))
            {
                bool isValidated = System.Web.Security.Membership.ValidateUser(un, pw);

                if (isValidated)
                {
                    var webContext = HttpContext.Current;
                    var aspNetCoreContext = webContext.Items["Microsoft.AspNetCore.Http.HttpContext"] as Microsoft.AspNetCore.Http.HttpContext;

                    if (BlogConfig.SingleSignOn && aspNetCoreContext != null)
                    {
                        var userClaims = new List<Claim>
                        {
                            new Claim(ClaimTypes.Name, un)
                        };
                        var userIdentity = new ClaimsIdentity(userClaims, CookieAuthenticationDefaults.AuthenticationScheme);

                        // Use ASP.NET Core native authentication
                        aspNetCoreContext.SignInAsync(
                            CookieAuthenticationDefaults.AuthenticationScheme,
                            new ClaimsPrincipal(userIdentity),
                            new AuthenticationProperties { IsPersistent = rememberMe }
                        ).GetAwaiter().GetResult();

                        return true;
                    }

                    DateTime expirationDate = DateTime.Now.AddMinutes(30); // Default timeout

                    // Create claims for the user
                    var authClaims = new List<Claim>
                    {
                        new Claim(ClaimTypes.Name, un),
                        new Claim("UserData", $"{SecurityValidationKey}{AUTH_TKT_USERDATA_DELIMITER}{Blog.CurrentInstance.Id}")
                    };

                    var authIdentity = new ClaimsIdentity(authClaims, CookieAuthenticationDefaults.AuthenticationScheme);
                    var claimsPrincipal = new ClaimsPrincipal(authIdentity);

                    var authProperties = new AuthenticationProperties
                    {
                        IsPersistent = rememberMe,
                        ExpiresUtc = rememberMe ? expirationDate.ToUniversalTime() : (DateTimeOffset?)null
                    };

                    var authTicket = new AuthenticationTicket(claimsPrincipal, authProperties, CookieAuthenticationDefaults.AuthenticationScheme);

                    // Sign in the user
                    string encryptedTicket = GetTicketDataFormat().Protect(authTicket);

                    if (aspNetCoreContext != null)
                    {
                        // Use ASP.NET Core cookie handling
                        var cookieOptions = new CookieOptions
                        {
                            HttpOnly = true,
                            Path = "/"
                        };

                        if (rememberMe)
                        {
                            cookieOptions.Expires = expirationDate;
                        }

                        aspNetCoreContext.Response.Cookies.Append(FormsAuthCookieName, encryptedTicket, cookieOptions);
                    }
                    else
                    {
                        // Fallback to System.Web
                        var cookie = new System.Web.HttpCookie(FormsAuthCookieName, encryptedTicket)
                        {
                            HttpOnly = true,
                            Path = "/"
                        };

                        if (rememberMe)
                        {
                            cookie.Expires = expirationDate;
                        }

                        webContext.Response.Cookies.Add(cookie);
                    }

                    string returnUrl = webContext.Request.QueryString["returnUrl"];

                    // ignore Return URLs not beginning with a forward slash, such as remote sites.
                    if (Security.IsLocalUrl(returnUrl))
                    {
                        webContext.Response.Redirect(returnUrl);
                    }
                    else
                    {
                        webContext.Response.Redirect(Utils.RelativeWebRoot);
                    }

                    return true;
                }
            }

            return false;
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
        /// If the current user is authenticated, returns the current MembershipUser. If not, returns null. This is just a shortcut to Membership.GetUser().
        /// </summary>
        public static BlogEngine.Core.MembershipUser CurrentMembershipUser
        {
            get
            {
                return Membership.GetUser();
            }
        }

        /// <summary>
        /// Gets the current user for the current HttpContext.
        /// </summary>
        /// <remarks>
        /// This should always return HttpContext.Current.User. That value and Thread.CurrentPrincipal can't be
        /// guaranteed to always be the same value, as they can be set independently from one another. Looking
        /// through the .Net source, the System.Web.Security.Roles class also returns the HttpContext's User.
        /// </remarks>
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
        /// Returns an IEnumerable of Rights that belong to the ecurrent user.
        /// </summary>
        /// <returns></returns>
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
        /// <param name="right"></param>
        /// <param name="redirectToLoginPage">
        /// If true and user does not have rights, redirects to the login page.
        /// If false and user does not have rights, throws a security exception.
        /// </param>
        public static void DemandUserHasRight(Rights right, bool redirectToLoginPage)
        {
            DemandUserHasRight(AuthorizationCheck.HasAny, redirectToLoginPage, new[] { right });
        }

        /// <summary>
        /// If the current user does not have the requested rights, either redirects to the login page,
        /// or throws a SecurityException.
        /// </summary>
        /// <param name="authCheck"></param>
        /// <param name="redirectIfUnauthorized">
        /// If true and user does not have rights, redirects to the login page or homepage.
        /// If false and user does not have rights, throws a security exception.
        /// </param>
        /// <param name="rights"></param>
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

            // If the user was just redirected from the login page to the current page,
            // we will then redirect them to the homepage, rather than back to the
            // login page to prevent confusion.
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
        /// <param name="right"></param>
        /// <returns></returns>
        public static bool IsAuthorizedTo(Rights right)
        {
            return Right.HasRight(right, Security.GetCurrentUserRoles());
        }

        /// <summary>
        /// Returns whether the current user passes authorization on the rights based on the given AuthorizationCheck.
        /// </summary>
        /// <param name="authCheck"></param>
        /// <param name="rights"></param>
        /// <returns></returns>
        public static bool IsAuthorizedTo(AuthorizationCheck authCheck, IEnumerable<Rights> rights)
        {
            if (!rights.Any())
            {
                // Always return false for this. If there's a mistake where authorization
                // is being checked for on an empty collection, we don't want to return
                // true.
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
        /// <param name="roleName">The name of the role.</param>
        /// <returns>true if the roleName is a system role, otherwiser false</returns>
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
        /// <param name="authCheck"></param>
        /// <param name="rights"></param>
        /// <returns></returns>
        public static bool IsAuthorizedTo(AuthorizationCheck authCheck, params Rights[] rights)
        {
            return IsAuthorizedTo(authCheck, rights.ToList());
        }

        #endregion

        #region "Methods"

        /// <summary>
        /// Helper method that returns the correct roles based on authentication.
        /// </summary>
        /// <returns></returns>
        public static string[] GetCurrentUserRoles()
        {
            if (!IsAuthenticated)
            {
                // This needs to be recreated each time, because it's possible
                // that the array can fall into the wrong hands and then someone
                // could alter it.
                return new[] { BlogConfig.AnonymousRole };
            }
            else
            {
                return Roles.GetRolesForUser();
            }
        }

        /// <summary>
        /// Impersonates a user for the duration of the HTTP request.
        /// </summary>
        /// <param name="username">The username</param>
        /// <param name="password">The password</param>
        /// <returns>True if the credentials are correct and impersonation succeeds</returns>
        public static bool ImpersonateUser(string username, string password)
        {
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
                return false;

            CustomIdentity identity = new CustomIdentity(username, password);
            if (!identity.IsAuthenticated) { return false; }

            CustomPrincipal principal = new CustomPrincipal(identity);

            // Make the custom principal be the user for the rest of this request.
            HttpContext.Current.User = principal;

            return true;
        }
        public Security(RequestDelegate next)
        {
            _next = next;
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
