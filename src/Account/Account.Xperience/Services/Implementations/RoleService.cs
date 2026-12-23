using CMS.DataEngine;
using CMS.Helpers;
using CMS.Membership;
using Kentico.Membership;
using Microsoft.AspNetCore.Identity;

namespace Account.Services.Implementations
{
    public class RoleService<TUser, TRole>(IRoleStore<TRole> roleStore,
                                           IUserStore<TUser> userStore,
                                           IInfoProvider<MemberRoleMemberInfo> memberRoleMemberInfoProvider,
                                           IInfoProvider<MemberRoleInfo> memberRoleInfoProvider,
                                           IProgressiveCache progressiveCache) : IRoleService where TUser : ApplicationUser, new() where TRole : ApplicationRole, new()
    {
        private readonly IRoleStore<TRole> _roleStore = roleStore;
        private readonly IUserStore<TUser> _userStore = userStore;
        private readonly IInfoProvider<MemberRoleMemberInfo> _memberRoleMemberInfoProvider = memberRoleMemberInfoProvider;
        private readonly IInfoProvider<MemberRoleInfo> _memberRoleInfoProvider = memberRoleInfoProvider;
        private readonly IProgressiveCache _progressiveCache = progressiveCache;

        public async Task CreateRoleIfNotExisting(string roleName, string siteName)
        {
            // This will create if it doesn't exist, if it does then it's fine.
            await _roleStore.CreateAsync(new TRole() {
                Name = roleName,
                NormalizedName = roleName.Normalize()
            }, CancellationToken.None);
        }

        public async Task SetUserRole(int userID, string roleName, string siteName, bool roleToggle)
        {
            var user = await _userStore.FindByIdAsync(userID.ToString(), CancellationToken.None);

            if (user != null) {
                var roleLookup = await MemberRoleNameToMemberRoleID();
                if (!roleLookup.TryGetValue(roleName.ToLower(), out var roleId)) {
                    // Create it
                    var memberRole = new MemberRoleInfo() {
                        MemberRoleName = roleName,
                        MemberRoleDisplayName = roleName,
                        MemberRoleDescription = string.Empty,
                        MemberRoleGUID = Guid.NewGuid()
                    };
                    await _memberRoleInfoProvider.SetAsync(memberRole);
                    roleId = memberRole.MemberRoleID;
                }
                if (roleToggle) {
                    await _memberRoleMemberInfoProvider.SetAsync(new MemberRoleMemberInfo() {
                        MemberRoleMemberMemberRoleID = roleId,
                        MemberRoleMemberMemberID = userID
                    });
                } else if ((await _memberRoleMemberInfoProvider.Get()
                        .WhereEquals(nameof(MemberRoleMemberInfo.MemberRoleMemberMemberID), userID)
                        .WhereEquals(nameof(MemberRoleMemberInfo.MemberRoleMemberMemberRoleID), roleId)
                        .GetEnumerableTypedResultAsync()).FirstOrMaybe().TryGetValue(out var existing)) {
                    await _memberRoleMemberInfoProvider.DeleteAsync(existing);
                }
            }
        }

        private async Task<Dictionary<string, int>> MemberRoleNameToMemberRoleID()
        {
            return await _progressiveCache.LoadAsync(async cs => {
                if (cs.Cached) {
                    cs.CacheDependency = CacheHelper.GetCacheDependency($"{MemberRoleInfo.OBJECT_TYPE}|all");
                }
                return (await _memberRoleInfoProvider.Get()
                .GetEnumerableTypedResultAsync())
                .ToDictionary(key => key.MemberRoleName.ToLower(), value => value.MemberRoleID);

            }, new CacheSettings(CacheMinuteTypes.VeryLong.ToDouble(), "RoleService", nameof(MemberRoleNameToMemberRoleID)));
        }
    }
}
