using CMS.ContentEngine;
using CMS.DataEngine;
using CMS.Helpers;
using CMS.Websites;
using CMS.Websites.Routing;
using Generic;
using Kentico.Content.Web.Mvc;
using Navigation.Services;

namespace Navigation.Repositories.Implementations
{
    public class SiteMapRepository(IUrlResolver urlResolver,
        IContentItemLanguageMetadataRepository contentItemLanguageMetadataRepository,
        ISiteMapCustomizationService siteMapCustomizationService,
        IContentQueryModelTypeMapper contentQueryModelTypeMapper,
        IDynamicNavigationRepository dynamicNavigationRepository,
        ILanguageRepository languageRepository,
        IWebsiteChannelContext websiteChannelContext,
        IContentTranslationInformationRepository webpageUrlRepository,
        BaselineNavigationOptions baselineNavigationOptions,
        IContentRetriever contentRetriever,
        IInfoProvider<DataClassInfo> dataClassInfoProvider,
        IProgressiveCache progressiveCache) : ISiteMapRepository, ISiteMapService
    {
        private readonly IUrlResolver _urlResolver = urlResolver;
        private readonly IContentItemLanguageMetadataRepository _contentItemLanguageMetadataRepository = contentItemLanguageMetadataRepository;
        private readonly ISiteMapCustomizationService _siteMapCustomizationService = siteMapCustomizationService;
        private readonly IContentQueryModelTypeMapper _contentQueryModelTypeMapper = contentQueryModelTypeMapper;
        private readonly IDynamicNavigationRepository _dynamicNavigationRepository = dynamicNavigationRepository;
        private readonly ILanguageRepository _languageRepository = languageRepository;
        private readonly IWebsiteChannelContext _websiteChannelContext = websiteChannelContext;
        private readonly IContentTranslationInformationRepository _webpageUrlRepository = webpageUrlRepository;
        private readonly BaselineNavigationOptions _baselineNavigationOptions = baselineNavigationOptions;
        private readonly IContentRetriever _contentRetriever = contentRetriever;
        private readonly IInfoProvider<DataClassInfo> _dataClassInfoProvider = dataClassInfoProvider;
        private readonly IProgressiveCache _progressiveCache = progressiveCache;

        public async Task<IEnumerable<SitemapNode>> GetSiteMapUrlSetAsync()
        {
            // Get anything inheriting the IBaseMetadata
            var baseMetadataWebPageItems = await _contentRetriever.RetrievePagesOfReusableSchemas<IWebPageFieldsSource>([IBaseMetadata.REUSABLE_FIELD_SCHEMA_NAME], new RetrievePagesOfReusableSchemasParameters() {
                ChannelName = _websiteChannelContext.WebsiteChannelName,
                PathMatch = PathMatch.Section("/"),
                IncludeUrlPath = true,
                LanguageName = _languageRepository.DefaultLanguageForWebsiteChannel(_websiteChannelContext.WebsiteChannelID).CodeName.GetValueOrDefault("en"),
                UseLanguageFallbacks = true,
                IncludeSecuredItems = false,
                IsForPreview = false
            }, query =>
            query.Where(where => where.WhereEmpty(nameof(IBaseMetadata.MetaData_NoIndex)).Or().WhereEquals(nameof(IBaseMetadata.MetaData_NoIndex), false))
            , new RetrievalCacheSettings("GetIBaseMetadataWebPageItems", CacheMinuteTypes.Long.ToTimeSpan()));
            
            // Get other content items that are not these web pages
            var baseMetadataWebPageItemContentIDs = baseMetadataWebPageItems.Select(x => x.SystemFields.ContentItemID);
            var baseMetadataContentItems = await _contentRetriever.RetrieveContentOfReusableSchemas<IContentItemFieldsSource>([IBaseMetadata.REUSABLE_FIELD_SCHEMA_NAME], new RetrieveContentOfReusableSchemasParameters() {
                IncludeUrlPath = true,
                LanguageName = _languageRepository.DefaultLanguageForWebsiteChannel(_websiteChannelContext.WebsiteChannelID).CodeName.GetValueOrDefault("en"),
                UseLanguageFallbacks = true,
                IncludeContentTypeFields = true,
                IncludeSecuredItems = false,
                IsForPreview = false 
            }, query =>
            query.Where(where => where.WhereEmpty(nameof(IBaseMetadata.MetaData_NoIndex)).Or().WhereEquals(nameof(IBaseMetadata.MetaData_NoIndex), false)
                .WhereNotIn(nameof(ContentItemFields.ContentItemID), baseMetadataWebPageItemContentIDs))
            , new RetrievalCacheSettings("GetIBaseMetadataContentItems", CacheMinuteTypes.Long.ToTimeSpan()));

            // Also handle any Navigation Items
            var navItems = await _contentRetriever.RetrievePagesOfContentTypes<IWebPageFieldsSource>([Generic.Navigation.CONTENT_TYPE_NAME], new RetrievePagesOfContentTypesParameters() {
                ChannelName = _websiteChannelContext.WebsiteChannelName,
                LanguageName = _languageRepository.DefaultLanguageForWebsiteChannel(_websiteChannelContext.WebsiteChannelID).CodeName.GetValueOrDefault("en"),
                UseLanguageFallbacks = true,
                IncludeSecuredItems = false,
                IsForPreview = false
            });

            // filter by public only
            var publicItemsOnly = baseMetadataWebPageItems.Union(baseMetadataContentItems).Union(navItems).Where(x => x.HasAccess(null));

            // Finally convert
            return await ConvertToSitemapNode(publicItemsOnly, _baselineNavigationOptions.ShowPagesNotTranslatedInSitemapUrlSet);
        }

        public async Task<IEnumerable<SitemapNode>> ConvertToSitemapNode(IEnumerable<IContentItemFieldsSource> contentItemFieldsSource, bool showPagesNotTranslatedInSitemapUrlSet)
        {
            var nodes = new List<SitemapNode>();
            var contentTypeIdToName = await ContentTypeIDToName();
            foreach (var group in contentItemFieldsSource.GroupBy(x => contentTypeIdToName[x.SystemFields.ContentItemContentTypeID])) {
                if ((await _siteMapCustomizationService.CustomizeCasting(group.Key, group)).TryGetValue(out var sitemapNodes)) {
                    nodes.AddRange(sitemapNodes);
                } else if (group.First() is IWebPageContentQueryDataContainer) {
                    foreach (IWebPageContentQueryDataContainer item in group.Cast<IWebPageContentQueryDataContainer>()) {
                        nodes.AddRange(await WebPageContentItemToSitemapNode(item, showPagesNotTranslatedInSitemapUrlSet));
                    }
                }
            }

            return nodes;
        }

        private async Task<Dictionary<int, string>> ContentTypeIDToName()
        {
            return await _progressiveCache.LoadAsync(async cs => {
                if (cs.Cached) {
                    cs.CacheDependency = CacheHelper.GetCacheDependency($"{DataClassInfo.OBJECT_TYPE}|all");
                }
                return (await _dataClassInfoProvider.Get()
                .Columns(nameof(DataClassInfo.ClassID), nameof(DataClassInfo.ClassName))
                .GetEnumerableTypedResultAsync()).ToDictionary(key => key.ClassID, value => value.ClassName);
            }, new CacheSettings(CacheMinuteTypes.VeryLong.ToDouble(), "ContentTypeIDToName"));
        }

        /// <summary>
        /// Default logic, handles the Navigation Item type logic
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        private async Task<IEnumerable<SitemapNode>> WebPageContentItemToSitemapNode(IWebPageContentQueryDataContainer data, bool showPagesNotTranslatedInSitemapUrlSet)
        {
            if (data.ContentTypeName.Equals(Generic.Navigation.CONTENT_TYPE_NAME, StringComparison.OrdinalIgnoreCase)) {
                var navItem = _contentQueryModelTypeMapper.Map<Generic.Navigation>(data);
                var navNodes = new List<SitemapNode>();

                // Don't do automatic (should be caught by other page types) and don't do external links
                if (!navItem.NavigationType.Equals("automatic", StringComparison.OrdinalIgnoreCase) && !navItem.NavigationLinkUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase)) {
                    navNodes.Add(new SitemapNode(navItem.NavigationLinkUrl));
                }

                // Add dynamic sub nav items if available
                if (navItem.IsDynamic && !string.IsNullOrWhiteSpace(navItem.DynamicCodeName)) {
                    var dynamicSubItems = await _dynamicNavigationRepository.GetDynamicNavigation(navItem.DynamicCodeName);
                    navNodes.AddRange(dynamicSubItems.Where(x => x.LinkHref.HasValue && !x.LinkHref.Value.StartsWith("http", StringComparison.OrdinalIgnoreCase)).Select(x => new SitemapNode(x.LinkHref.Value)));
                }
                return navNodes;
            }

            var urlSummary = await _webpageUrlRepository.GetWebpageTranslationSummaries(data.WebPageItemID, data.WebPageItemWebsiteChannelID);
            if(!showPagesNotTranslatedInSitemapUrlSet) {
                urlSummary = urlSummary.Where(x => x.TranslationExists);
            }

            // Use summaries instead so we can get other languages
            if (urlSummary.Any()) {
                var firstItem = urlSummary.Where(x => x.IsDefaultLanguage).FirstOrMaybe().GetValueOrDefault(urlSummary.First());
                var otherItems = urlSummary.Except([firstItem]);
                return [new SitemapNode(_urlResolver.ResolveUrl(firstItem.Url)) {
                    LastModificationDate = (await _contentItemLanguageMetadataRepository.GetOptimizedContentItemLanguageMetadata(data, true, true)).TryGetValue(out var webPageMetaData) ? webPageMetaData.ContentItemLanguageMetadataModifiedWhen : Maybe.None,
                    OtherLanguageCodeToUrl = otherItems.ToDictionary(key => key.LanguageName.ToLower(), value => value.Url)
                }];
            } else {
                // Need to get default one
                return [new SitemapNode(_urlResolver.ResolveUrl($"/{data.WebPageUrlPath}")) {
                    LastModificationDate = (await _contentItemLanguageMetadataRepository.GetOptimizedContentItemLanguageMetadata(data, true, true)).TryGetValue(out var webPageMetaData) ? webPageMetaData.ContentItemLanguageMetadataModifiedWhen : Maybe.None,
                }];
            }
        }
    }
}
