using CMS.ContentEngine;
using CMS.Helpers;
using CMS.Websites;
using CMS.Websites.Routing;
using Generic;
using Kentico.Content.Web.Mvc;

namespace TabbedPages.Repositories.Implementations
{
    public class TabRepository(IIdentityService identityService,
        ICacheDependencyScopedBuilderFactory cacheDependencyBuilderFactory,
        IProgressiveCache progressiveCache,
        ICacheRepositoryContext cacheRepositoryContext,
        IContentQueryExecutor contentQueryExecutor,
        IWebsiteChannelContext websiteChannelContext,
        IHttpContextAccessor httpContextAccessor) : ITabRepository
    {
        private readonly IIdentityService _identityService = identityService;
        private readonly ICacheDependencyScopedBuilderFactory _cacheDependencyBuilderFactory = cacheDependencyBuilderFactory;
        private readonly IProgressiveCache _progressiveCache = progressiveCache;
        private readonly ICacheRepositoryContext _cacheRepositoryContext = cacheRepositoryContext;
        private readonly IContentQueryExecutor _contentQueryExecutor = contentQueryExecutor;
        private readonly IWebsiteChannelContext _websiteChannelContext = websiteChannelContext;
        private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;

        public async Task<IEnumerable<TabItem>> GetTabsAsync(TreeIdentity parentIdentity)
        {
            // Need both path and the parent for dependencies and lookup
            if(!(await parentIdentity.GetOrRetrievePageID(_identityService)).TryGetValue(out var parentWebPageID)
                || !(await parentIdentity.GetOrRetrievePathChannelLookup(_identityService)).TryGetValue(out var pathChannelLookup)) {
                return [];
            }

            // Add children to the dependencies
            var builder = _cacheDependencyBuilderFactory.Create()
                .WebPagePath(pathChannelLookup.Path, PathTypeEnum.Children);
            var websiteChannelName = _websiteChannelContext.WebsiteChannelName;
            var childTabs = await _progressiveCache.LoadAsync(async cs => {
                var innerBuilder = _cacheDependencyBuilderFactory.Create(false);

                var webpageQuery = new ContentItemQueryBuilder().ForContentType(Tab.CONTENT_TYPE_NAME, query => query    
                    .ForWebsite(websiteChannelName, includeUrlPath: false)
                    .Where(where => where.WhereEquals(nameof(WebPageFields.WebPageItemParentID), parentWebPageID))
                ).WithCultureContext(_cacheRepositoryContext);

                var tabPages = await _contentQueryExecutor.GetMappedWebPageResult<Tab>(webpageQuery, new ContentQueryExecutionOptions() { ForPreview = _cacheRepositoryContext.PreviewEnabled(), IncludeSecuredItems = true });

                innerBuilder.WebPages(tabPages);

                if(cs.Cached) {
                    cs.CacheDependency = innerBuilder.AddKeys(builder.GetKeys()).GetCMSCacheDependency();
                }
                // Cast to DTO with permissions
                return new DTOWithDependencies<IEnumerable<Tab>>(tabPages, additionalDependencies: [.. builder.GetKeys()]);
            }, new CacheSettings(60, "GetTabs", websiteChannelName, parentWebPageID, _cacheRepositoryContext.ToCacheNameIdentifier()));

            // Add keys to 
            builder.AddKeys(childTabs.AdditionalDependencies);

            // Filter out tabs not authorized
            var filteredTabs = childTabs.Result.Where(x => x.HasAccess(_httpContextAccessor.HttpContext?.User));

            // return TabItems
            return filteredTabs.Select(x => new TabItem(x.TabName, x.SystemFields.WebPageItemID));

        }
    }

    
}
