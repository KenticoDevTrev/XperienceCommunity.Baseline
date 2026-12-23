using CMS.MediaLibrary;
using Kentico.Content.Web.Mvc;
using Kentico.Content.Web.Mvc.Routing;
using System.Data;
using System.Text.Json;
using System.Web;

namespace Core.Repositories.Implementation
{
    public class MediaRepository(IProgressiveCache progressiveCache,
        ICacheDependencyScopedBuilderFactory cacheDependencyBuilderFactory,
        IContentItemMediaCustomizer contentItemMediaCustomizer,
        IIdentityService identityService,
        IPreferredLanguageRetriever preferredLanguageRetriever,
        IContentItemMediaMetadataQueryEditor contentItemMediaMetadataQueryEditor,
        MediaFileOptions mediaFileOptions,
        IContentQueryExecutor contentQueryExecutor,
        ICacheRepositoryContext cacheRepositoryContext,
        ICacheDependenciesScope cacheDependenciesScope,
        ILanguageRepository languageFallbackRepository,
        IPageContextRepository pageContextRepository,
        IInfoProvider<ContentLanguageInfo> contentLanguageInfoProvider,
        IClassContentTypeAssetConfigurationRepository classContentTypeAssetConfigurationRepository,
        ILanguageIdentifierRepository languageIdentifierRepository) : IMediaRepository
    {

        private readonly IProgressiveCache _progressiveCache = progressiveCache;
        private readonly ICacheDependencyScopedBuilderFactory _cacheDependencyBuilderFactory = cacheDependencyBuilderFactory;
        private readonly IContentItemMediaCustomizer _contentItemMediaCustomizer = contentItemMediaCustomizer;
        private readonly IIdentityService _identityService = identityService;
        private readonly IPreferredLanguageRetriever _preferredLanguageRetriever = preferredLanguageRetriever;
        private readonly IContentItemMediaMetadataQueryEditor _contentItemMediaMetadataQueryEditor = contentItemMediaMetadataQueryEditor;
        private readonly MediaFileOptions _mediaFileOptions = mediaFileOptions;
        private readonly IContentQueryExecutor _contentQueryExecutor = contentQueryExecutor;
        private readonly ICacheRepositoryContext _cacheRepositoryContext = cacheRepositoryContext;
        private readonly ICacheDependenciesScope _cacheDependenciesScope = cacheDependenciesScope;
        private readonly ILanguageRepository _languageFallbackRepository = languageFallbackRepository;
        private readonly IPageContextRepository _pageContextRepository = pageContextRepository;
        private readonly IInfoProvider<ContentLanguageInfo> _contentLanguageInfoProvider = contentLanguageInfoProvider;
        private readonly IClassContentTypeAssetConfigurationRepository _classContentTypeAssetConfigurationRepository = classContentTypeAssetConfigurationRepository;
        private readonly ILanguageIdentifierRepository _languageIdentifierRepository = languageIdentifierRepository;

        #region "Content Items"

        public async Task<Result<MediaItem>> GetContentItemAsset(ContentIdentity contentItem, Guid assetFieldGuid, string? language = null) => (await GetContentItemAssetsInternal([contentItem], Maybe.None, assetFieldGuid, language)).TryGetFirst(out var firstResult) ? firstResult : Result.Failure<MediaItem>("Could not find asset given the information");

        public async Task<Result<MediaItem>> GetContentItemAsset(ContentIdentity contentItem, string assetFieldName, string? language = null) => (await GetContentItemAssetsInternal([contentItem], assetFieldName, Maybe.None, language)).TryGetFirst(out var firstResult) ? firstResult : Result.Failure<MediaItem>("Could not find asset given the information");

        public Task<IEnumerable<MediaItem>> GetContentItemAssets(IEnumerable<ContentIdentity> contentItems, string? language = null) => GetContentItemAssetsInternal(contentItems, Maybe.None, Maybe.None, language);

        public Task<IEnumerable<MediaItem>> GetContentItemAssets(IEnumerable<ContentIdentity> contentItems, Guid assetFieldGuid, string? language = null) => GetContentItemAssetsInternal(contentItems, Maybe.None, assetFieldGuid, language);

        public Task<IEnumerable<MediaItem>> GetContentItemAssets(IEnumerable<ContentIdentity> contentItems, string assetFieldName, string? language = null) => GetContentItemAssetsInternal(contentItems, assetFieldName, Maybe.None, language);

        public Task<IEnumerable<MediaItem>> GetContentItemAssets(ContentIdentity contentItem, string? language = null) => GetContentItemAssets([contentItem], language);

        private async Task<IEnumerable<MediaItem>> GetContentItemAssetsInternal(IEnumerable<ContentIdentity> contentItems, Maybe<string> assetFieldName, Maybe<Guid> assetFieldGuid, string? language = null)
        {
            var contentIdentitiesByType = await SortByContentType(contentItems);
            var mediaItems = new List<MediaItem>();

            // Retrieve assets for all fields, separated by type
            var classNameToAssetConfiguration = await _classContentTypeAssetConfigurationRepository.GetClassNameToContentTypeAssetConfigurationDictionary();
            foreach (var type in contentIdentitiesByType.Keys) {
                // Retrieve configuration
                if (!classNameToAssetConfiguration.TryGetValue(type, out var contentAssetConfiguration)) {
                    continue;
                }

                // Get applicable Asset Field(s)
                var assetFields = contentAssetConfiguration.AssetFields.Where(x =>
                    (assetFieldName.HasNoValue && assetFieldGuid.HasNoValue) ||
                    x.AssetFieldName.Equals(assetFieldName.GetValueOrDefault(string.Empty), StringComparison.OrdinalIgnoreCase) ||
                    x.FieldGuid.Equals(assetFieldGuid.GetValueOrDefault(Guid.Empty))
                ).ToList();

                // Retrieve and convert to Media Item
                if (assetFields.Count != 0) {
                    mediaItems.AddRange(await GetContentItemsOfSameTypeToMediaItem(type, contentIdentitiesByType[type], assetFields, language ?? _preferredLanguageRetriever.Get(), contentAssetConfiguration.PreCache));
                }
            }

            return mediaItems;
        }

        #endregion

        #region "Content Item Language Metadata"

        public async Task<Result<MediaItem>> GetContentItemLanguageMetadataAsset(int? contentItemMetadataId, Guid assetFieldGuid)
        {
            if ((await GetContentIdentityAndLanguage(contentItemMetadataId)).TryGetValue(out var identityAndLanguage)) {
                return (await GetContentItemAssetsInternal([identityAndLanguage.ContentIdentity], Maybe.None, assetFieldGuid, identityAndLanguage.Language)).TryGetFirst(out var mediaItem) ? mediaItem : Result.Failure<MediaItem>("No media item found");
            }
            return Result.Failure<MediaItem>("Content Item Metadata ID not provided and there is no current page context");
        }

        public async Task<Result<MediaItem>> GetContentItemLanguageMetadataAsset(int? contentItemMetadataId, string assetFieldName)
        {
            if ((await GetContentIdentityAndLanguage(contentItemMetadataId)).TryGetValue(out var identityAndLanguage)) {
                return (await GetContentItemAssetsInternal([identityAndLanguage.ContentIdentity], assetFieldName, Maybe.None, identityAndLanguage.Language)).TryGetFirst(out var mediaItem) ? mediaItem : Result.Failure<MediaItem>("No media item found");
            }
            return Result.Failure<MediaItem>("Content Item Metadata ID not provided and there is no current page context");
        }

        public async Task<IEnumerable<MediaItem>> GetContentItemLanguageMetadataAssets(int? contentItemMetadataId)
        {
            if ((await GetContentIdentityAndLanguage(contentItemMetadataId)).TryGetValue(out var identityAndLanguage)) {
                return await GetContentItemAssetsInternal([identityAndLanguage.ContentIdentity], Maybe.None, Maybe.None, identityAndLanguage.Language);
            }
            return [];
        }

        #endregion

        #region "Content Item Language Metadata Helpers"

        private async Task<Result<ContentIdentityAndLanguage>> GetContentIdentityAndLanguage(int? contentItemMetadataId)
        {
            if (contentItemMetadataId.AsMaybe().TryGetValue(out var metadataId)
                && (await GetContentItemMetadataIdToIdentityAndLanguage()).TryGetValue(metadataId, out var identityAndLang)
                ) {
                return new ContentIdentityAndLanguage(identityAndLang.ContentIdentity, identityAndLang.Language);
            } else if ((await _pageContextRepository.GetCurrentPageAsync()).TryGetValue(out var currentPage)) {
                return new ContentIdentityAndLanguage(currentPage.ContentIdentity, _preferredLanguageRetriever.Get().ToLowerInvariant());
            }
            return Result.Failure<ContentIdentityAndLanguage>("Cannot find proper content item based on given data");
        }

        private async Task<Dictionary<int, ContentIdentityAndLanguage>> GetContentItemMetadataIdToIdentityAndLanguage()
        {
            var builder = _cacheDependencyBuilderFactory.Create(false)
                .AddKey("contentitem|all")
                .ObjectType(ContentLanguageInfo.OBJECT_TYPE);

            return await _progressiveCache.LoadAsync(async cs => {
                if (cs.Cached) {
                    cs.CacheDependency = builder.GetCMSCacheDependency();
                }
                var langById = (await _contentLanguageInfoProvider.Get()
                .Columns(nameof(ContentLanguageInfo.ContentLanguageID), nameof(ContentLanguageInfo.ContentLanguageName))
                .GetEnumerableTypedResultAsync()).ToDictionary(key => key.ContentLanguageID, value => value.ContentLanguageName.ToLowerInvariant());

                var query = @$"SELECT {nameof(ContentItemFields.ContentItemID)}, {nameof(ContentItemFields.ContentItemGUID)}, {nameof(ContentItemFields.ContentItemName)}, ContentItemLanguageMetadataID, ContentItemLanguageMetadataContentLanguageID FROM [CMS_ContentItemLanguageMetadata]
    inner join CMS_ContentItem on ContentItemID = ContentItemLanguageMetadataContentItemID";

                return ((await XperienceCommunityConnectionHelper.ExecuteQueryAsync(query, [], QueryTypeEnum.SQLQuery)).Tables[0].Rows.Cast<DataRow>())
                .ToDictionary(key => (int)key["ContentItemLanguageMetadataID"], value => new ContentIdentityAndLanguage(new ContentIdentity() {
                    ContentID = (int)value[nameof(ContentItemFields.ContentItemID)],
                    ContentGuid = (Guid)value[nameof(ContentItemFields.ContentItemGUID)],
                    ContentName = (string)value[nameof(ContentItemFields.ContentItemName)]
                }, langById[(int)value["ContentItemLanguageMetadataContentLanguageID"]]));
            }, new CacheSettings(CacheMinuteTypes.VeryLong.ToDouble(), "GetContentItemMetadataIdToIdentityAndLanguage"));
        }

        #endregion

        #region "Content Item Asset Helpers"

       

        private async Task<IEnumerable<MediaItem>> GetContentItemsOfSameTypeToMediaItem(string contentType, IEnumerable<ContentIdentity> contentItems, IEnumerable<AssetFieldIdentifier> assetFields, string language, bool useCache)
        {
            var cacheBuilder = _cacheDependencyBuilderFactory.Create(false).ContentType(contentType);

            if (useCache && cacheBuilder.DependenciesNotTouchedSince(new TimeSpan(0, 0, 30))) {
                // Use Cached Result
                var dictionary = await GetCachedContentGuidToFieldGuidToLanguageMediaItems(contentType);
                var mediaItems = new List<MediaItem>();
                foreach (var contentItem in contentItems) {
                    if ((await contentItem.GetOrRetrieveContentGuid(_identityService)).TryGetValue(out var contentItemGuid)
                        && dictionary.TryGetValue(contentItemGuid, out var fieldToLangMediaItemDictionary)) {
                        foreach (var assetField in assetFields) {
                            if (fieldToLangMediaItemDictionary.TryGetValue(assetField.FieldGuid, out var langToMediaDictionary)) {
                                // Find the best language match of the given available assets
                                if ((await _languageFallbackRepository.GetLanguagueToSelect(langToMediaDictionary.Keys, language, true)).TryGetValue(out var lang)) {
                                    mediaItems.Add(langToMediaDictionary[lang.ToLowerInvariant()]);
                                }
                            }
                        }
                    }
                }
                return mediaItems;
            } else {

                // Still cache, but do so individually and only for a shorter period of time.
                var mediaItems = await _progressiveCache.LoadAsync(async cs => {
                    // Will add dependency keys if user sets in their customizations
                    _cacheDependenciesScope.Begin();

                    var queryResults = await _contentItemMediaMetadataQueryEditor.CustomizeMediaQuery(contentType, contentItems, assetFields, language);

                    // If not handled, then do a normal query getting only the fields needed.
                    if (!queryResults.TryGetValue(out var queryBuilder)) {
                        queryBuilder = new ContentItemQueryBuilder()
                            .ForContentType(contentType, query => query
                                .Columns(
                                    assetFields.SelectMany(x => new string[] { x.AssetFieldName, x.TitleFieldName, x.DescriptionFieldName.GetValueOrDefault(string.Empty) })
                                        .Except([string.Empty])
                                        .Union([nameof(ContentItemFields.ContentItemGUID), nameof(ContentItemFields.ContentItemCommonDataContentLanguageID)])
                                        .Distinct().ToArray()
                                        )
                                .InContentIdentities(contentItems)
                            )
                            .InLanguage(language, useLanguageFallbacks: true);
                    }

                    // Execute
                    var result = await _contentQueryExecutor.GetResult(builder: queryBuilder, options: new ContentQueryExecutionOptions().WithPreviewModeContext(_cacheRepositoryContext), resultSelector: async (fileItem) => {
                        var mediaItems = new List<MediaItem>();
                        foreach (var assetField in assetFields) {
                            if ((await ParseMediaItem(fileItem, assetField)).TryGetValue(out var mediaItem)) {
                                mediaItems.Add(mediaItem);
                            }
                        }
                        return mediaItems;
                    });

                    // Combine media items
                    var allMediaItems = result.SelectMany(x => x);

                    // Media Guid is the Content Item Guid
                    var internalBuilder = _cacheDependencyBuilderFactory.Create(false).ContentItemsOnLanguage(allMediaItems.Select(x => x.MediaGUID), language);

                    // Get any keys from customize interface calls
                    var keys = _cacheDependenciesScope.End();

                    if(cs.Cached) {
                        cs.CacheDependency = CacheHelper.GetCacheDependency(keys);
                    }

                    return new MediaItemsAndKeys(allMediaItems, keys);

                }, new CacheSettings(CacheMinuteTypes.Medium.ToDouble(), "GetContentItemsOfSameTypeToMediaItem", contentType, contentItems.Select(x => x.GetCacheKey()).StringJoin("|"), language, assetFields.Select(x => x.FieldGuid.ToString()).Join("|")));

                // Add dependencies to the cache scope
                var builder = _cacheDependencyBuilderFactory.Create()
                    .AddKeys(mediaItems.Keys);

                return mediaItems.MediaItems;
            }
        }


        private async Task<Dictionary<Guid, Dictionary<Guid, Dictionary<string, MediaItem>>>> GetCachedContentGuidToFieldGuidToLanguageMediaItems(string contentType)
        {
            var builder = _cacheDependencyBuilderFactory.Create(false)
                .ContentType(contentType);

            return await _progressiveCache.LoadAsync(async cs => {

                // Will add dependency keys if user sets in their customizations
                _cacheDependenciesScope.Begin();

                var configuration = await _classContentTypeAssetConfigurationRepository.GetClassNameToContentTypeAssetConfigurationDictionary();
                if (!configuration.TryGetValue(contentType.ToLowerInvariant(), out var classAssetConfiguration)) {
                    return [];
                }

                var queryResults = await _contentItemMediaMetadataQueryEditor.CustomizeMediaQueryAllCached(contentType, classAssetConfiguration.AssetFields);

                // If not handled, then do a normal query getting only the fields needed.
                if (!queryResults.TryGetValue(out var queryBuilder)) {
                    queryBuilder = new ContentItemQueryBuilder()
                        .ForContentType(contentType, query => query
                            .Columns(
                                classAssetConfiguration.AssetFields.SelectMany(x => new string[] { x.AssetFieldName, x.TitleFieldName, x.DescriptionFieldName.GetValueOrDefault(string.Empty) })
                                .Except([string.Empty])
                                .Union([nameof(ContentItemFields.ContentItemGUID), nameof(ContentItemFields.ContentItemCommonDataContentLanguageID)])
                                .Distinct().ToArray())
                        );
                }

                // Execute
                var allContentItemDataContainers = await _contentQueryExecutor.GetResult(builder: queryBuilder, options: new ContentQueryExecutionOptions().WithPreviewModeContext(_cacheRepositoryContext), resultSelector: (contentItemDataContainer) => {
                    return contentItemDataContainer;
                });

                var compiledDictionary = new Dictionary<Guid, Dictionary<Guid, Dictionary<string, MediaItem>>>();
                foreach (var contentItemDataContainer in allContentItemDataContainers) {
                    if (!compiledDictionary.TryGetValue(contentItemDataContainer.ContentItemGUID, out Dictionary<Guid, Dictionary<string, MediaItem>>? contentItemDictionary)) {
                        contentItemDictionary = [];
                        compiledDictionary.Add(contentItemDataContainer.ContentItemGUID, contentItemDictionary);
                    }

                    var language = _languageIdentifierRepository.LanguageIdToName(contentItemDataContainer.ContentItemCommonDataContentLanguageID).ToLowerInvariant();

                    foreach (var assetField in classAssetConfiguration.AssetFields) {
                        if (!contentItemDictionary.TryGetValue(assetField.FieldGuid, out Dictionary<string, MediaItem>? languageToMediaItemDictionary)) {
                            languageToMediaItemDictionary = [];
                            contentItemDictionary.Add(assetField.FieldGuid, languageToMediaItemDictionary);
                        }

                        // get language
                        if ((await ParseMediaItem(contentItemDataContainer, assetField)).TryGetValue(out var mediaItem)) {
                            languageToMediaItemDictionary.TryAdd(language, mediaItem);
                        }
                    }
                }

                // Add Keys and set dependencies
                if (cs.Cached) {
                    cs.CacheDependency = builder.AddKeys(_cacheDependenciesScope.End()).GetCMSCacheDependency();
                }

                return compiledDictionary;
            }, new CacheSettings(CacheMinuteTypes.VeryLong.ToDouble(), "GetCachedContentGuidToFieldGuidToLanguageMediaItems", contentType, _cacheRepositoryContext.GetCacheKey()));
        }

        private async Task<Result<MediaItem>> ParseMediaItem(IContentQueryDataContainer fileItem, AssetFieldIdentifier assetField)
        {
            if (!JsonSerializer.Deserialize<ContentItemAssetMetadata>(fileItem.GetValue<string>(assetField.AssetFieldName)).AsMaybe().TryGetValue(out var metaData)) {
                return Result.Failure<MediaItem>($"Content Item Asset Metadata was not found on the field [{assetField.AssetFieldName}]");
            }
            var title = fileItem.GetValue<string>(assetField.TitleFieldName);

            var description = Maybe<string>.None;
            try {
                description = assetField.DescriptionFieldName.TryGetValue(out var descriptionFieldName) ? fileItem.GetValue<string>(descriptionFieldName).AsNullOrWhitespaceMaybe() : Maybe<string>.None;
            } catch (Exception) {
                // ignore
            }

            var language = _languageIdentifierRepository.LanguageIdToName(fileItem.ContentItemCommonDataContentLanguageID);

            var permanentUrl = $"/getcontentasset/{fileItem.ContentItemGUID}/{assetField.FieldGuid}/{metaData.Name}?language={language}";
            var directUrl = $"/getcontentasset/{fileItem.ContentItemGUID}/{assetField.FieldGuid}/{metaData.Name}?language={language}";
            //var directUrl = $"/assets/contentitems/{fileItem.ContentItemGUID.ToString()[..2]}/{attachmentFieldGuid}/{metaData.Identifier}{metaData.Extension}".ToLower();

            var mediaItem = new MediaItem(new ContentItemMediaIdentifiers(fileItem.ContentItemGUID, assetField.FieldGuid, assetField.AssetFieldName, metaData.Identifier, language), metaData.Name, title, metaData.Extension, directUrl, permanentUrl) {
                MediaDescription = description
            };

            if ((await _contentItemMediaCustomizer.GetMediaMetadata(fileItem, metaData, mediaItem)).TryGetValue(out var customMediaMetadata)) {
                mediaItem = mediaItem with { MetaData = Maybe.From(customMediaMetadata) };
            }

            return mediaItem;

        }

        private async Task<Dictionary<string, List<ContentIdentity>>> SortByContentType(IEnumerable<ContentIdentity> contentItems)
        {
            var contentIdentitiesByType = new Dictionary<string, List<ContentIdentity>>();
            foreach (var contentItem in contentItems) {
                if ((await _identityService.GetContentType(contentItem)).TryGetValue(out var type)) {
                    if (!contentIdentitiesByType.TryGetValue(type.ToLowerInvariant(), out var identityList)) {
                        identityList = [];
                        contentIdentitiesByType.Add(type.ToLowerInvariant(), identityList);
                    }
                    identityList.Add(contentItem);
                }
            }
            return contentIdentitiesByType;
        }

        #endregion

        #region "Other Helpers"

        public async Task<Result<MediaItem>> GetMediaItemFromUrl(string url)
        {
            if (url.IsContentAssetUrl() && url.ParseGuidFromAssetUrl().TryGetValue(out var mediaContentAssetGuid)
                && (await GetContentItemAsset(mediaContentAssetGuid.ContentItemGuid.ToContentIdentity(), mediaContentAssetGuid.FieldGuid, url.GetContentAssetUrlLanguage().AsNullableValue())).TryGetValue(out var contentMediaItem)) {
                return contentMediaItem;
            }
            return Result.Failure<MediaItem>("Url is not a /getcontentasset url.");
        }

        #endregion

        #region "Media Helpers"

        private static readonly string[] _imageExtensions = ["png", "gif", "bmp", "jpg", "jpeg", "webp"];

        #endregion

        #region "Data Holder Records"

        private record ContentIdentityAndLanguage(ContentIdentity ContentIdentity, string Language);
        private record MediaItemsAndKeys(IEnumerable<MediaItem> MediaItems, string[] Keys);

    #endregion
}
}
