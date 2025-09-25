namespace BlogEngine.Core
{
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;

    /// <summary>
    /// Implementation of a SiteMapProvider that is Rights aware.
    /// </summary>
    public class SecuritySiteMapProvider
    {
        /// <summary>
        /// Returns whether the SiteMapNode is accessible to the current user.
        /// </summary>
        public virtual bool IsAccessibleToUser(HttpContext context, SiteMapNode node)
        {
            // We are checking Rights, and other custom attributes here.
            // Roles may also be part of the SiteMapNode. Check for that first.
            // If false, return false, otherwise, continue with our checks.

            bool primaryBlogInstanceOnly;
            if (!string.IsNullOrWhiteSpace(node["primaryBlogInstanceOnly"]) && bool.TryParse(node["primaryBlogInstanceOnly"], out primaryBlogInstanceOnly))
            {
                if (primaryBlogInstanceOnly && !Blog.CurrentInstance.IsPrimary)
                {
                    return false;
                }
            }

            if (!String.IsNullOrWhiteSpace(node["rights"]))
            {
                // By default, all specified Rights must exist.
                // We allow this to be overridden via the "rightsAuthorizationCheck"
                // attribute.

                AuthorizationCheck authCheck = AuthorizationCheck.HasAll;
                if (!String.IsNullOrWhiteSpace(node["rightsAuthorizationCheck"]))
                {
                    authCheck = Utils.ParseEnum<AuthorizationCheck>(node["rightsAuthorizationCheck"], AuthorizationCheck.HasAll);
                }

                string[] rightsRaw = node["rights"].Split(new char[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries);

                List<Rights> rightsToCheck = new List<Rights>();
                foreach (string r in rightsRaw)
                {
                    Rights right = Utils.ParseEnum<Rights>(r.Trim(), Rights.None);
                    if (right != Rights.None)
                        rightsToCheck.Add(right);
                }

                if (rightsToCheck.Count > 0)
                {
                    return Security.IsAuthorizedTo(authCheck, rightsToCheck.ToArray());
                }
            }

            return true;
        }

        /// <summary>
        /// Represents a node in the site map
        /// </summary>
        public class SiteMapNode
        {
            private Dictionary<string, string> attributes = new Dictionary<string, string>();

            /// <summary>
            /// Gets or sets the attribute value for the given key
            /// </summary>
            public string this[string key]
            {
                get
                {
                    if (attributes.TryGetValue(key, out string value))
                    {
                        return value;
                    }
                    return null;
                }
                set
                {
                    attributes[key] = value;
                }
            }
        }
    }
}
