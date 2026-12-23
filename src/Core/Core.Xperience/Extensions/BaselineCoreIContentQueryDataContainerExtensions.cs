#pragma warning disable IDE0130 // Namespace does not match folder structure
namespace CMS.ContentEngine
#pragma warning restore IDE0130 // Namespace does not match folder structure
{
    public static class BaselineCoreIContentQueryDataContainerExtensions
    {
        public static ContentIdentity ToContentIdentity(this IContentQueryDataContainer webpageData) => new() {
            ContentID = webpageData.ContentItemID,
            ContentGuid = webpageData.ContentItemGUID,
            ContentName = webpageData.ContentItemName
        };
    }
}
