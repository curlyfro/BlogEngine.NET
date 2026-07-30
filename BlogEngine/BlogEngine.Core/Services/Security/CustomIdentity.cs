namespace BlogEngine.Core
{
    using System;
    using System.Security.Principal;

    /// <summary>
    /// IIdentity class used for authentication.
    /// </summary>
    /// <remarks>
    /// Need to inherit from MarshalByRefObject to prevent runtime errors with Cassini when using a custom identity.
    /// </remarks>
    public class CustomIdentity : MarshalByRefObject, IIdentity
    {
        /// <summary>
        /// Gets the type of authentication used by BlogEngine.NET.
        /// </summary>
        public string AuthenticationType
        {
            get { return "BlogEngine.NET Custom Identity"; }
        }

        private bool _isAuthenticated;

        /// <summary>
        /// Gets a value that indicates whether the user has been authenticated.
        /// </summary>
        public bool IsAuthenticated
        {
            get { return _isAuthenticated; }
        }

        private string _name;

        /// <summary>
        /// Gets the name of the current user.
        /// </summary>
        public string Name
        {
            get { return _name; }
        }

        /// <summary>
        /// Creates a new intance using the specified username and isAuthenticated bit.
        /// </summary>
        /// <param name="username">The user's username.</param>
        /// <param name="isAuthenticated">Whether or not the user is authenticated.</param>
        public CustomIdentity(string username, bool isAuthenticated)
        {
            _name = username;
            _isAuthenticated = isAuthenticated;
        }

        /// <summary>
        /// Creates a new instance, authenticating the user using the given credentials.
        /// </summary>
        /// <param name="username">The user's username.</param>
        /// <param name="password">The user's password.</param>
        /// <param name="membershipValidator">A function that validates the user's credentials (replaces Membership.ValidateUser).</param>
        // [PORT-TODO: System.Web.Security.Membership.ValidateUser does not exist in ASP.NET Core. Replaced with a Func<string,string,bool> delegate parameter. Callers must provide a validation implementation (e.g. via ASP.NET Core Identity UserManager.CheckPasswordAsync).]
        public CustomIdentity(string username, string password, Func<string, string, bool> membershipValidator)
        {
            if (String.IsNullOrWhiteSpace(username))
                throw new ArgumentNullException(nameof(username));

            if (String.IsNullOrWhiteSpace(password))
                throw new ArgumentNullException(nameof(password));

            if (membershipValidator == null)
                throw new ArgumentNullException(nameof(membershipValidator));

            if (!membershipValidator(username, password)) { return; }

            _isAuthenticated = true;
            _name = username;
        }
    }
}
