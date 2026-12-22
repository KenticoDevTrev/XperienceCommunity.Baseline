namespace Core.Repositories
{
    public interface IMediaRepository
    {
        /// <summary>
        /// Gets the Content Item Assets from any Asset Field.  If language is not provided, will use current language.
        /// </summary>
        /// <param name="contentItem"></param>
        /// <param name="language"></param>
        /// <returns></returns>
        Task<IEnumerable<MediaItem>> GetContentItemAssets(IEnumerable<ContentIdentity> contentItems, string? language = null);

        /// <summary>
        /// Gets the Content Item Assets from the specified Asset Field.
        /// </summary>
        /// <param name="contentItems"></param>
        /// <param name="assetFieldGuid"></param>
        /// <param name="language"></param>
        /// <returns></returns>
        Task<IEnumerable<MediaItem>> GetContentItemAssets(IEnumerable<ContentIdentity> contentItems, Guid assetFieldGuid, string? language = null);

        /// <summary>
        /// Gets the Content Item Assets from any Asset Field.  If language is not provided, will use current language.
        /// </summary>
        /// <param name="contentItems"></param>
        /// <param name="assetFieldName"></param>
        /// <param name="language"></param>
        /// <returns></returns>
        Task<IEnumerable<MediaItem>> GetContentItemAssets(IEnumerable<ContentIdentity> contentItems, string assetFieldName, string? language = null);

        /// <summary>
        /// Gets the Content Item Assets from any Asset Field.  If language is not provided, will use current language.
        /// </summary>
        /// <param name="contentItem"></param>
        /// <param name="language"></param>
        /// <returns></returns>
        Task<IEnumerable<MediaItem>> GetContentItemAssets(ContentIdentity contentItem, string? language = null);

        /// <summary>
        /// Gets the Content Item Asset from the specified Asset Field.  If language is not provided, will use current language.
        /// </summary>
        /// <param name="contentItem"></param>
        /// <param name="assetFieldGuid"></param>
        /// <param name="language"></param>
        /// <returns></returns>
        Task<Result<MediaItem>> GetContentItemAsset(ContentIdentity contentItem, Guid assetFieldGuid, string? language = null);

        /// <summary>
        /// Gets the Content Item Asset from the specified Asset Field.  If language is not provided, will use current language.
        /// </summary>
        /// <param name="contentItem"></param>
        /// <param name="assetFieldGuid"></param>
        /// <param name="language"></param>
        /// <returns></returns>
        Task<Result<MediaItem>> GetContentItemAsset(ContentIdentity contentItem, string assetFieldName, string? language = null);


        /// <summary>
        /// Gets the Content Item Assets from any Asset Field for the specific content item.
        /// </summary>
        /// <param name="contentItemMetadataId">The Content Item Metadata Id, if not provided will use the current context to try to find it</param>
        /// <returns></returns>
        Task<IEnumerable<MediaItem>> GetContentItemLanguageMetadataAssets(int? contentItemMetadataId);

        /// <summary>
        /// Gets the Content Item Assets from the specified Asset Field for the specific content item.
        /// </summary>
        /// <param name="contentItemMetadataId">The Content Item Metadata Id, if not provided will use the current context to try to find it</param>
        /// <param name="assetFieldGuid"></param>
        /// <returns></returns>
        Task<Result<MediaItem>> GetContentItemLanguageMetadataAsset(int? contentItemMetadataId, Guid assetFieldGuid);

        /// <summary>
        /// Gets the Content Item Assets from the specified Asset Field for the specific content item.
        /// </summary>
        /// <param name="contentItemMetadataId">The Content Item Metadata Id, if not provided will use the current context to try to find it</param>
        /// <param name="assetFieldName"></param>
        /// <returns></returns>
        Task<Result<MediaItem>> GetContentItemLanguageMetadataAsset(int? contentItemMetadataId, string assetFieldName);

        /// <summary>
        /// Attempts to get the Media from the given Url (only works on /getattachment (KX13), /getcontentasset (XbyK), and /getmedia urls)
        /// </summary>
        /// <param name="url">The URL</param>
        /// <returns>The Media Item if it is found</returns>
        Task<Result<MediaItem>> GetMediaItemFromUrl(string url);

    }
}
