using AngleSharp.Common;
using CMS.ContentEngine;
using CMS.DataEngine;
using CMS.Helpers;
using CMS.Membership;
using CMS.Websites.Routing;
using Kentico.Membership;
using Microsoft.AspNetCore.Identity;

namespace Account.Repositories.Implementations
{
    public class RoleRepository<TUser, TRole>(IRoleStore<TRole> roleStore,
                                IWebsiteChannelContext websiteChannelContext,
                                IInfoProvider<MemberRoleInfo> memberRoleInfoProvider,
                                IProgressiveCache progressiveCache,
                                IUserStore<TUser> userStore) : IRoleRepository where TUser : ApplicationUser, new() where TRole : ApplicationRole, new()
    {
        private readonly IRoleStore<TRole> _roleStore = roleStore;
        private readonly IWebsiteChannelContext _websiteChannelContext = websiteChannelContext;
        private readonly IInfoProvider<MemberRoleInfo> _memberRoleInfoProvider = memberRoleInfoProvider;
        private readonly IProgressiveCache _progressiveCache = progressiveCache;
        private readonly IUserStore<TUser> _userStore = userStore;

        public async Task<Result<RoleItem>> GetRoleAsync(string roleName, string siteName)
        {
            var role = await _roleStore.FindByNameAsync(roleName.Normalize(), CancellationToken.None);
            if (role == null) {
                return Result.Failure<RoleItem>($"Role {roleName} not found.");
            }

            // get guid and other info from it
            if ((await MemberRoleIdToInfo()).TryGetValue(role.Id, out var tagInfo)) {
                return new RoleItem(_websiteChannelContext.WebsiteChannelID.ToObjectIdentity(), role.Id, tagInfo.MemberRoleDisplayName, tagInfo.MemberRoleName.Normalize(), tagInfo.MemberRoleGUID);
            } else {
                return new RoleItem(_websiteChannelContext.WebsiteChannelID.ToObjectIdentity(), role.Id, role.Name ?? roleName, role.NormalizedName ?? roleName, Guid.Empty);
            }
        }

        public async Task<Dictionary<int, MemberRoleInfo>> MemberRoleIdToInfo()
        {
            return await _progressiveCache.LoadAsync(async cs => {
                if (cs.Cached) {
                    cs.CacheDependency = CacheHelper.GetCacheDependency($"{TagInfo.OBJECT_TYPE}|all");
                }
                return (await _memberRoleInfoProvider.Get()
                .GetEnumerableTypedResultAsync())
                .ToDictionary(key => key.MemberRoleID, value => value);
            }, new CacheSettings(CacheMinuteTypes.Long.ToDouble(), "MemberRoleIdToInfo"));
        }

        /// <summary>
        /// In Xperience by Kentico, there are no longer resource names and permissions
        /// </summary>
        /// <param name="userID"></param>
        /// <param name="resourceName"></param>
        /// <param name="permissionName"></param>
        /// <param name="siteName"></param>
        /// <returns></returns>
        public Task<bool> UserHasPermissionAsync(int userID, string resourceName, string permissionName, string siteName)
        {
            throw new NotSupportedException("Xperience by Kentico's Member Roles no longer are tied to Module Permissions.  Use a custom IAuthorize logic if needed or add additional member roles to accomodate these checks");
        }

        public async Task<bool> UserInRoleAsync(int userID, string roleName, string siteName)
        {
            var user = await _userStore.FindByIdAsync(userID.ToString(), CancellationToken.None);
            if(user == null) {
                return false;
            }
            // get roles
            var roles = await _progressiveCache.LoadAsync(async cs => {
                if (cs.Cached) {
                    cs.CacheDependency = CacheHelper.GetCacheDependency($"{MemberRoleMemberInfo.OBJECT_TYPE}|all");
                }
                return (await _memberRoleInfoProvider.Get()
                .Source(x => x.InnerJoin<MemberRoleMemberInfo>(nameof(MemberRoleInfo.MemberRoleID), nameof(MemberRoleMemberInfo.MemberRoleMemberMemberRoleID)))
                .WhereEquals(nameof(MemberRoleMemberInfo.MemberRoleMemberMemberID), userID)
                .Columns(nameof(MemberRoleInfo.MemberRoleName))
                .GetEnumerableTypedResultAsync()).Select(x => x.MemberRoleName);
            }, new CacheSettings(CacheMinuteTypes.Medium.ToDouble(), "RoleRepository", nameof(UserInRoleAsync), userID));

            return roles.Contains(roleName, StringComparer.OrdinalIgnoreCase);
        }
    }
}
