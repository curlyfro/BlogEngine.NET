namespace BlogEngine.Core
{
    using System;
    using System.Security.Principal;

    /// <summary>
    /// Custom IPrincipal class used for authorization.
    /// </summary>
    public class CustomPrincipal : IPrincipal
    {
        private IIdentity _identity;
        private readonly Func<string, string, bool> _roleChecker;

        /// <summary>
        /// Gets the identity of the current principal.
        /// </summary>
        public IIdentity Identity
        {
            get { return _identity; }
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

            // [PORT-TODO: System.Web.Security.Roles.IsUserInRole does not exist in ASP.NET Core. Replaced with an injected Func<string,string,bool> delegate. Callers must provide a role-checking implementation (e.g. via ASP.NET Core Identity RoleManager/UserManager).]
            return _roleChecker(Identity.Name, roleName);
        }

        /// <summary>
        /// Creates a new instance using the given IIdentity object.
        /// </summary>
        /// <param name="identity">The identity for the principal.</param>
        /// <param name="roleChecker">A function that checks if a user is in a role (replaces Roles.IsUserInRole). Parameters: (username, roleName) => bool.</param>
        public CustomPrincipal(IIdentity identity, Func<string, string, bool> roleChecker)
        {
            _identity = identity;
            _roleChecker = roleChecker ?? throw new ArgumentNullException(nameof(roleChecker));
        }
    }
}
