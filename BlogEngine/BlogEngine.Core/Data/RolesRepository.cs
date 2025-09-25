using BlogEngine.Core.Data.Contracts;
using BlogEngine.Core.Data.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace BlogEngine.Core.Data
{
    /// <summary>
    /// Static helper class to replace System.Web.Security.Roles functionality
    /// </summary>
    public static class RoleHelper
    {
        /// <summary>
        /// Gets all roles in the system
        /// </summary>
        /// <returns>Array of role names</returns>
        public static string[] GetAllRoles()
        {
            // This is a temporary implementation
            // Should be replaced with proper ASP.NET Core Identity integration
            return new string[] { "Administrators", "Editors", "Users" };
        }

        /// <summary>
        /// Checks if role exists
        /// </summary>
        /// <param name="roleName">Role name</param>
        /// <returns>True if exists</returns>
        public static bool RoleExists(string roleName)
        {
            return GetAllRoles().Contains(roleName);
        }

        /// <summary>
        /// Creates a new role
        /// </summary>
        /// <param name="roleName">Role name</param>
        public static void CreateRole(string roleName)
        {
            // Implementation needed for ASP.NET Core Identity
        }

        /// <summary>
        /// Deletes a role
        /// </summary>
        /// <param name="roleName">Role name</param>
        public static void DeleteRole(string roleName)
        {
            // Implementation needed for ASP.NET Core Identity
        }

        /// <summary>
        /// Checks if user is in role
        /// </summary>
        /// <param name="userId">User ID</param>
        /// <param name="roleName">Role name</param>
        /// <returns>True if user is in role</returns>
        public static bool IsUserInRole(string userId, string roleName)
        {
            // Implementation needed for ASP.NET Core Identity
            return false;
        }
    }
    /// <summary>
    /// Roles repository
    /// </summary>
    public class RolesRepository : IRolesRepository
    {
        /// <summary>
        /// Post list
        /// </summary>
        /// <param name="filter">Filter expression</param>
        /// <param name="order">Order expression</param>
        /// <param name="skip">Records to skip</param>
        /// <param name="take">Records to take</param>
        /// <returns>List of roles</returns>
        public IEnumerable<RoleItem> Find(int take = 10, int skip = 0, string filter = "", string order = "")
        {
            if (!Security.IsAuthorizedTo(BlogEngine.Core.Rights.ViewRoles))
                throw new System.UnauthorizedAccessException();

            var roles = new List<RoleItem>();

            if (string.IsNullOrEmpty(filter)) filter = "1 == 1";
            if (string.IsNullOrEmpty(order)) order = "RoleName";

            roles.AddRange(RoleHelper.GetAllRoles().Select(r => new RoleItem
                { RoleName = r, IsSystemRole = Security.IsSystemRole(r) }));

            roles.Sort((r1, r2) => string.Compare(r1.RoleName, r2.RoleName));

            return roles;
        }

        /// <summary>
        /// Get single role
        /// </summary>
        /// <param name="id">Role name</param>
        /// <returns>User object</returns>
        public RoleItem FindById(string id)
        {
            if (!Security.IsAuthorizedTo(BlogEngine.Core.Rights.ViewRoles))
                throw new System.UnauthorizedAccessException();

            var roles = new List<Data.Models.RoleItem>();
            roles.AddRange(RoleHelper.GetAllRoles().Select(r => new Data.Models.RoleItem { RoleName = r, IsSystemRole = Security.IsSystemRole(r) }));

            return roles.FirstOrDefault(r => r.RoleName.ToLower() == id.ToLower());
        }

        /// <summary>
        /// Add new role
        /// </summary>
        /// <param name="role">Blog user</param>
        /// <returns>Saved user</returns>
        public RoleItem Add(Data.Models.RoleItem role)
        {
            if (!Security.IsAuthorizedTo(Rights.CreateNewRoles))
            {
                throw new System.UnauthorizedAccessException();
            }
            else if (String.IsNullOrWhiteSpace(role.RoleName))
            {
                throw new ApplicationException("Role name is required");
            }
            else if (RoleHelper.RoleExists(role.RoleName))
            {
                throw new ApplicationException("Role already exists");
            }
            else
            {
                try
                {
                    RoleHelper.CreateRole(role.RoleName);
                    return FindById(role.RoleName);
                }
                catch (Exception ex)
                {
                    Utils.Log(string.Format("Error adding role", ex));
                    throw new ApplicationException("Error adding new role");
                }
            }
        }

        /// <summary>
        /// Update role
        /// </summary>
        /// <param name="role">New role</param>
        /// <param name="oldRole">Role to update</param>
        /// <returns>True on success</returns>
        public bool Update(RoleItem role, string oldRole)
        {
            if (!Security.IsAuthorizedTo(Rights.EditRoles))
                throw new System.UnauthorizedAccessException();

            var updateRole = RoleHelper.GetAllRoles().FirstOrDefault(r => r.ToString() == oldRole);

            if (updateRole == null)
                throw new ApplicationException("Role not found");

            updateRole = role.RoleName;

            return true;
        }

        /// <summary>
        /// Delete role
        /// </summary>
        /// <param name="id">User ID</param>
        /// <returns>True on success</returns>
        public bool Remove(string id)
        {
            if (!Security.IsAuthorizedTo(Rights.DeleteRoles))
                throw new System.UnauthorizedAccessException();

            if (String.IsNullOrWhiteSpace(id))
                throw new ApplicationException("Role name is required");

            try
            {
                Right.OnRoleDeleting(id);
                RoleHelper.DeleteRole(id);
                return true;
            }
            catch (Exception ex)
            {
                Utils.Log("Error deleting role", ex);
                return false;
            }
        }

        /// <summary>
        /// Get role rights
        /// </summary>
        /// <param name="role">Role</param>
        /// <returns>Collection of rights</returns>
        public IEnumerable<Group> GetRoleRights(string role)
        {
            if (!Security.IsAuthorizedTo(BlogEngine.Core.Rights.ViewRoles))
                throw new System.UnauthorizedAccessException();

            var groups = new List<Group>();

            // store the category for each Rights.
            var rightCategories = new Dictionary<BlogEngine.Core.Rights, string>();
            var roleRights = BlogEngine.Core.Right.GetRights(role);

            foreach (FieldInfo fi in typeof(BlogEngine.Core.Rights).GetFields(BindingFlags.Static | BindingFlags.GetField | BindingFlags.Public))
            {
                BlogEngine.Core.Rights right = (BlogEngine.Core.Rights)fi.GetValue(null);

                if (right != BlogEngine.Core.Rights.None)
                {
                    RightDetailsAttribute rightDetails = null;

                    foreach (Attribute attrib in fi.GetCustomAttributes(true))
                    {
                        if (attrib is RightDetailsAttribute)
                        {
                            rightDetails = (RightDetailsAttribute)attrib;
                            break;
                        }
                    }

                    var category = rightDetails == null ? RightCategory.General : rightDetails.Category;

                    var group = groups.FirstOrDefault(g => g.Title == category.ToString());

                    var prm = new Permission();
                    var rt = Right.GetRightByName(right.ToString());

                    prm.Id = right.ToString();
                    prm.Title = rt.DisplayName;
                    prm.IsChecked = roleRights.Contains(rt);

                    if (group == null)
                    {
                        var newGroup = new Group(category.ToString());
                        newGroup.Permissions.Add(prm);
                        groups.Add(newGroup);
                    }
                    else
                    {
                        group.Permissions.Add(prm);
                    }
                }
            }

            return groups;
        }

        /// <summary>
        /// Roles for user
        /// </summary>
        /// <param name="id">User id</param>
        /// <returns>Roles</returns>
        public IEnumerable<Data.Models.RoleItem> GetUserRoles(string id)
        {
            if (!Security.IsAuthorizedTo(BlogEngine.Core.Rights.ViewRoles))
                throw new System.UnauthorizedAccessException();

            var roles = new List<Data.Models.RoleItem>();

            roles.AddRange(RoleHelper.GetAllRoles()
                .Where(r => r != "Anonymous")
                .Select(r => new Data.Models.RoleItem {
                    RoleName = r,
                    IsSystemRole = Security.IsSystemRole(r),
                    IsChecked = RoleHelper.IsUserInRole(id, r)
                }));

            roles.Sort((r1, r2) => string.Compare(r1.RoleName, r2.RoleName));

            return roles;
        }

        /// <summary>
        /// Save rights
        /// </summary>
        /// <param name="rights">Rights</param>
        /// <param name="id">Role id</param>
        /// <returns>True if success</returns>
        public bool SaveRights(List<Data.Models.Group> rights, string id)
        {
            if (!Security.IsAuthorizedTo(Rights.EditRoles))
            {
                throw new System.UnauthorizedAccessException();
            }
            else if (String.IsNullOrWhiteSpace(id))
            {
                throw new ApplicationException("Invalid role name");
            }
            else if (rights == null)
            {
                throw new ApplicationException("Rights can not be null");
            }
            else
            {
                var rightsCollection = new Dictionary<string, bool>();

                foreach (var g in rights)
                {
                    foreach (var r in g.Permissions)
                    {
                        if (r.IsChecked)
                        {
                            rightsCollection.Add(r.Id, r.IsChecked);
                        }
                    }
                }

                foreach (var right in Right.GetAllRights())
                {
                    if (right.Flag != Rights.None)
                    {
                        if (rightsCollection.ContainsKey(right.Name))
                        {
                            right.AddRole(id);
                        }
                        else
                        {
                            right.RemoveRole(id);
                        }
                    }
                }
                BlogEngine.Core.Providers.BlogService.SaveRights();
                return true;
            }
        }
    }
}
