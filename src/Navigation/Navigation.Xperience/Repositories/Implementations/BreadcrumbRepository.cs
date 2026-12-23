using CMS.ContentEngine;
using CMS.DataEngine;
using CMS.Helpers;
using CMS.Localization;
using CMS.Websites;
using CMS.Websites.Routing;
using Core.Enums;
using Core.Models;
using Core.Repositories;
using Core.Services;
using Generic;
using Kentico.Content.Web.Mvc;
using Microsoft.Extensions.Localization;
using MVCCaching;
using Navigation.Models;
using XperienceCommunity.ChannelSettings.Repositories;

namespace Navigation.Repositories.Implementations
{
    public class BreadcrumbRepository(IUrlResolver urlResolver,
        ICacheDependencyScopedBuilderFactory cacheDependencyBuilderFactory,
        IStringLocalizer<SharedResources> stringLocalizer,
        IIdentityService identityService,
        IChannelCustomSettingsRepository channelCustomSettingsRepository,
        IProgressiveCache progressiveCache,
        IWebsiteChannelContext websiteChannelContext,
        ICacheRepositoryContext cacheRepositoryContext,
        IContentRetriever contentRetriever,
        IContentItemLanguageMetadataRepository contentItemLanguageMetadataRepository
        ) : IBreadcrumbRepository
    {
        private readonly IUrlResolver _urlResolver = urlResolver;
        private readonly ICacheDependencyScopedBuilderFactory _cacheDependencyBuilderFactory = cacheDependencyBuilderFactory;
        private readonly IStringLocalizer<SharedResources> _stringLocalizer = stringLocalizer;
        private readonly IIdentityService _identityService = identityService;
        private readonly IChannelCustomSettingsRepository _channelCustomSettingsRepository = channelCustomSettingsRepository;
        private readonly IProgressiveCache _progressiveCache = progressiveCache;
        private readonly IWebsiteChannelContext _websiteChannelContext = websiteChannelContext;
        private readonly ICacheRepositoryContext _cacheRepositoryContext = cacheRepositoryContext;
        private readonly IContentRetriever _contentRetriever = contentRetriever;
        private readonly IContentItemLanguageMetadataRepository _contentItemLanguageMetadataRepository = contentItemLanguageMetadataRepository;

        public Task<BreadcrumbJsonLD> BreadcrumbsToJsonLDAsync(IEnumerable<Breadcrumb> breadcrumbs, bool excludeFirst = true)
        {
            var itemListElement = new List<ItemListElementJsonLD>();
            int position = 0;
            foreach (Breadcrumb breadcrumb in (excludeFirst ? breadcrumbs.Skip(1) : breadcrumbs)) {
                position++;
                itemListElement.Add(new ItemListElementJsonLD(
                    position: position,
                    name: breadcrumb.LinkText,
                    item: _urlResolver.GetAbsoluteUrl(breadcrumb.LinkUrl)
                    )
               );
            }

            return Task.FromResult(new BreadcrumbJsonLD(itemListElement));
        }

        public async Task<List<Breadcrumb>> GetBreadcrumbsAsync(TreeIdentity treeIdentity, bool includeDefaultBreadcrumb = true)
        {
            if (!(await treeIdentity.GetOrRetrievePageID(_identityService)).TryGetValue(out var webPageItemID)) {
                return [];
            }
            var builder = _cacheDependencyBuilderFactory.Create();
            var breadcrumbsDictionary = await GetWebPageItemIDToBreadcrumbAndParent();

            bool isCurrentPage = true;
            List<Breadcrumb> breadcrumbs = [];
            var nextWebPageItemID = webPageItemID;
            while (breadcrumbsDictionary.ContainsKey(nextWebPageItemID)) {
                // Add dependency
                builder.WebPage(nextWebPageItemID);

                // Create or get breadcrumb
                var breadcrumbTuple = breadcrumbsDictionary[nextWebPageItemID];
                var breadcrumb = !isCurrentPage ? breadcrumbTuple.Item1 : new Breadcrumb(linkText: breadcrumbTuple.Item1.LinkText, linkUrl: breadcrumbTuple.Item1.LinkUrl, true);
                isCurrentPage = false;
                if (!string.IsNullOrWhiteSpace(breadcrumb.LinkText)) {
                    breadcrumbs.Add(breadcrumb);
                }
                nextWebPageItemID = breadcrumbTuple.Item2;
            }

            // Add given Top Level Breadcrumb if provided
            if (includeDefaultBreadcrumb) {
                breadcrumbs.Add(await GetDefaultBreadcrumbAsync());
            }

            // Reverse breadcrumb order
            breadcrumbs.Reverse();
            return breadcrumbs;
        }

        public async Task<Breadcrumb> GetDefaultBreadcrumbAsync()
        {
            var builder = _cacheDependencyBuilderFactory.Create();
            var settings = await _channelCustomSettingsRepository.GetSettingsModel<NavigationChannelSettings>();

            builder.AddKeys(_channelCustomSettingsRepository.GetSettingModelDependencyKeys<NavigationChannelSettings>())
                .Object("NittinLocalization.LocalizationTranslationItem", "generic.default.breadcrumbtext")
                .Object("NittinLocalization.LocalizationTranslationItem", "generic.default.breadcrumburl");

            return new Breadcrumb(linkText: _stringLocalizer.GetStringOrDefault("generic.default.breadcrumbtext", _stringLocalizer.GetStringOrDefault(settings.DefaultBreadcrumbText, "Home")),
                linkUrl: _stringLocalizer.GetStringOrDefault("generic.default.breadcrumburl", _stringLocalizer.GetStringOrDefault(settings.DefaultBreadcrumbUrl, "/")));
        }

        private async Task<Dictionary<int, Tuple<Breadcrumb, int>>> GetWebPageItemIDToBreadcrumbAndParent()
        {
            var settings = await _channelCustomSettingsRepository.GetSettingsModel<NavigationChannelSettings>();
            var builder = _cacheDependencyBuilderFactory.Create();
            builder.AddKeys(_channelCustomSettingsRepository.GetSettingModelDependencyKeys<NavigationChannelSettings>())
                .AddKey($"webpageitem|all");

            string[] validClassNames = [.. (settings.NavigationPageTypes ?? "").ToLower().Split(";|,".ToCharArray(), StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim())];
            var channelName = _websiteChannelContext.WebsiteChannelName;
            // Cache dependency should not extend to the CacheDependenciesStore as only the matching breadcrumbs should apply.
            return await _progressiveCache.LoadAsync(async cs => {
                if (cs.Cached) {
                    cs.CacheDependency = builder.GetCMSCacheDependency();
                }
                var results = validClassNames.Length != 0 ? await _contentRetriever.RetrievePagesOfContentTypes<IWebPageFieldsSource>(validClassNames, new RetrievePagesOfContentTypesParameters() {
                    ChannelName = channelName,
                    PathMatch = PathMatch.Section("/"),
                    IncludeUrlPath = true,
                    LanguageName = _cacheRepositoryContext.CurrentCulture(),
                    UseLanguageFallbacks = true,
                    IsForPreview = _cacheRepositoryContext.PreviewEnabled(),
                    IncludeContentTypeFields = false
                }) : await _contentRetriever.RetrieveAllPages<IWebPageFieldsSource>(new RetrieveAllPagesParameters() {
                    ChannelName = channelName,
                    PathMatch = PathMatch.Section("/"),
                    IncludeUrlPath = true,
                    LanguageName = _cacheRepositoryContext.CurrentCulture(),
                    UseLanguageFallbacks = true,
                    IsForPreview = _cacheRepositoryContext.PreviewEnabled(),
                    IncludeContentTypeFields = false
                });

                var webPageItemIDToBreadcrumbWithParent = new Dictionary<int, Tuple<Breadcrumb, int>>();

                var groupedResults = results.GroupBy(x => x.SystemFields.WebPageItemID);
                foreach (var item in groupedResults) {
                    var x = item.First();
                    int parentId = x.SystemFields.WebPageItemParentID;

                    var linkText = "";
                    try {
                        linkText = x is IBaseMetadata baseMetaData ? baseMetaData.MetaData_PageName : string.Empty;
                    } catch (Exception) {
                        // if try get value throws an exception (page doesn't inherit the BaseMetadata i suppose)
                    }
                    if (linkText.AsNullOrWhitespaceMaybe().HasNoValue
                        && (await _contentItemLanguageMetadataRepository.GetOptimizedContentItemLanguageMetadata(x, true, true)).TryGetValue(out var languageMetadata)) {
                        linkText = languageMetadata.ContentItemLanguageMetadataDisplayName;
                    }

                    webPageItemIDToBreadcrumbWithParent.Add(item.Key, new Tuple<Breadcrumb, int>(new Breadcrumb(linkText: linkText.AsNullOrWhitespaceMaybe().GetValueOrDefault(x.SystemFields.WebPageItemName), linkUrl: $"/{x.SystemFields.WebPageUrlPath}"), parentId));
                }
                return webPageItemIDToBreadcrumbWithParent;

            }, new CacheSettings(CacheMinuteTypes.VeryLong.ToDouble(), "GetWebPageItemIDToBreadcrumbAndParent", string.Join(",", validClassNames), channelName, _cacheRepositoryContext.ToCacheNameIdentifier()));
        }
    }
}
