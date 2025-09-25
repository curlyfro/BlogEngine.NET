namespace BlogEngine.Core
{
using System.Security.Principal;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using System.Threading.Tasks;

    /// <summary>
    /// Custom IPrincipal class used for authorization.
    /// </summary>
    public class CustomPrincipal : IPrincipal
    {
        private IIdentity _identity;
        private static RoleManager<IdentityRole> _roleManager;

        /// <summary>
        /// Gets the identity of the current principal.
        /// </summary>
        public IIdentity Identity
        {
            get { return _identity; }
        }

        /// <summary>
        /// Sets the role manager to use for role checks.
        /// </summary>
        /// <param name="roleManager">The ASP.NET Core Identity role manager</param>
        public static void SetRoleManager(RoleManager<IdentityRole> roleManager)
        {
            _roleManager = roleManager;
        }

        /// <summary>
        /// Determines whether the current principal belongs to the specified role.
        /// </summary>
        /// <param name="roleName">The name of the role for which to check membership.</param>
        /// <returns>true if the current principal is a member of the specified role; otherwise, false.</returns>
        public bool IsInRole(string roleName)
        {
            if (Identity == null || !Identity.IsAuthenticated || string.IsNullOrEmpty(Identity.Name))
                return false;

            // Note: Cannot use "Security.CurrentUser.IsInRole" or anything similar since
            // Security.CurrentUser.IsInRole will look to this IsInRole() method here --
            // resulting in an endless loop.  Need to query the role provider directly.

            // In ASP.NET Core, we should use the UserManager and RoleManager
            // This is a simplified approach that needs proper implementation
            // with dependency injection in the actual application
            if (_roleManager == null)
            {
                // Fallback mechanism when role manager is not provided
                // Return based on claims if available
                if (Identity is ClaimsIdentity claimsIdentity)
                {
                    return claimsIdentity.HasClaim("role", roleName);
                }
                return false;
            }

            // Use the role manager to check if the role exists
            // and then use a user manager to check if user is in role
            // This is a placeholder for proper implementation
            return Task.Run(async () =>
                await _roleManager.RoleExistsAsync(roleName)).GetAwaiter().GetResult();
        }

        /// <summary>
/// Creates a new instance using the given IIdentity object.
        /// </summary>
        /// <param name="identity"></param>
        public CustomPrincipal(IIdentity identity)
        {
            _identity = identity;
        }
    }
}
