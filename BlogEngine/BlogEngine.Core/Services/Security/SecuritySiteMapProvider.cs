namespace BlogEngine.Core
{
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;

    /// <summary>
    /// Implementation of a SiteMap provider that is Rights aware.
    /// </summary>
    public class SecuritySiteMapProvider
    {
        /// <summary>
        /// Returns whether the SiteMapNode is accessible to the current user.
        /// </summary>
        public virtual bool IsAccessibleToUser(HttpContext context, object node)
        {
            // We are checking Rights, and other custom attributes here.
            // Roles may also be part of the SiteMapNode.
            // In .NET 8, we'll need a different approach than relying on base class.

            // Legacy base class check removed

            // Adapted to work with a generic object instead of SiteMapNode
            bool primaryBlogInstanceOnly;
            var nodeAsDictionary = node as IDictionary<string, string>;
            if (nodeAsDictionary != null && !string.IsNullOrWhiteSpace(nodeAsDictionary["primaryBlogInstanceOnly"]) && bool.TryParse(nodeAsDictionary["primaryBlogInstanceOnly"], out primaryBlogInstanceOnly))
            {
                if (primaryBlogInstanceOnly && !Blog.CurrentInstance.IsPrimary)
                {
                    return false;
                }
            }

            if (nodeAsDictionary != null && !String.IsNullOrWhiteSpace(nodeAsDictionary["rights"]))
            {
                // By default, all specified Rights must exist.
                // We allow this to be overridden via the "rightsAuthorizationCheck"
                // attribute.

                AuthorizationCheck authCheck = AuthorizationCheck.HasAll;
                if (nodeAsDictionary != null && !String.IsNullOrWhiteSpace(nodeAsDictionary["rightsAuthorizationCheck"]))
                {
                    authCheck = Utils.ParseEnum<AuthorizationCheck>(nodeAsDictionary["rightsAuthorizationCheck"], AuthorizationCheck.HasAll);
                }

                string[] rightsRaw = nodeAsDictionary["rights"].Split(new char[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries);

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
    }
}
