using CMS.DataEngine;
using CMS.Helpers;
using CMS.Membership;

namespace Account.Repositories.Implementations
{
    /// <summary>
    /// Perhaps overly optimized, for sites with massive amounts of members and role retrieval, this should give the optimal performance.
    /// </summary>
    /// <param name="progressiveCache"></param>
    /// <param name="memberRoleMemberInfoProvider"></param>
    /// <param name="categoryCachedRepository"></param>
    public class UserRoleRepository(IProgressiveCache progressiveCache, IInfoProvider<MemberRoleMemberInfo> memberRoleMemberInfoProvider, IInfoProvider<MemberRoleInfo> memberRoleInfoProvider): IUserRoleRepository
    {
        private readonly IProgressiveCache _progressiveCache = progressiveCache;
        private readonly IInfoProvider<MemberRoleMemberInfo> _memberRoleMemberInfoProvider = memberRoleMemberInfoProvider;
        private readonly IInfoProvider<MemberRoleInfo> _memberRoleInfoProvider = memberRoleInfoProvider;

        public Task<IEnumerable<ObjectIdentityFilled>> GetUserRoles<TUser>(TUser user) where TUser : User => GetUserRoles(user.ToObjectIdentity());
        public async Task<IEnumerable<ObjectIdentityFilled>> GetUserRoles(ObjectIdentity user)
        {
            // Kentico's Member Store sets the user.Id to the MemberId if present.
            var roleIds = await _progressiveCache.LoadAsync(async (cs) => {
                if (cs.Cached) {
                    cs.CacheDependency = CacheHelper.GetCacheDependency($"{MemberRoleMemberInfo.OBJECT_TYPE}|all");
                }

                var query = _memberRoleMemberInfoProvider.Get()
                .Source(x => x.InnerJoin<MemberInfo>(nameof(MemberRoleMemberInfo.MemberRoleMemberMemberID), nameof(MemberInfo.MemberID)))
                .Columns(nameof(MemberRoleMemberInfo.MemberRoleMemberMemberRoleID));
                if (user.Id.TryGetValue(out var userId)) {
                    query.WhereEquals(nameof(MemberInfo.MemberID), userId);
                } else if (user.Guid.TryGetValue(out var userGuid)) {
                    query.WhereEquals(nameof(MemberInfo.MemberGuid), userGuid);
                } else {
                    query.WhereEquals(nameof(MemberInfo.MemberName), user.CodeName);
                }

                return (await query
                .GetEnumerableTypedResultAsync()
                ).Select(x => x.MemberRoleMemberMemberRoleID).ToList();
            }, new CacheSettings(20, "GetUserRoles_ByMemberRoleIDs_User", user.GetCacheKey()));
            var roleIdToRole = await GetRoleIdToRole();
            return roleIds.Select(x => roleIdToRole[x]).Select(x => new ObjectIdentityFilled(x.MemberRoleID, x.MemberRoleGUID, x.MemberRoleName));
        }

        private async Task<Dictionary<int, MemberRoleInfo>> GetRoleIdToRole()
        {
            return await _progressiveCache.LoadAsync(async cs => {
                if (cs.Cached) {
                    cs.CacheDependency = CacheHelper.GetCacheDependency($"{MemberRoleInfo.OBJECT_TYPE}|all");
                }
                return (await _memberRoleInfoProvider.Get()
                .GetEnumerableTypedResultAsync())
                .ToDictionary(key => key.MemberRoleID, value => value);
            }, new CacheSettings(CacheMinuteTypes.VeryLong.ToDouble(), nameof(GetRoleIdToRole)));
        }
    }
}
