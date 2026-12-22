namespace Core.Models
{
    public record ContentIdentity : ICacheKey
    {
        public Maybe<int> ContentID { get; init; }

        public Maybe<Guid> ContentGuid { get; init; }

        public Maybe<string> ContentName { get; init; }

        public string GetCacheKey()
        {
            return $"{ContentID.GetValueOrDefault(0)}|{ContentGuid.GetValueOrDefault(Guid.Empty)}|{ContentName.GetValueOrDefault(string.Empty)}";
        }

        public override int GetHashCode()
        {
            return GetCacheKey().GetHashCode();
        }
    }

    public record ContentCultureIdentity : ICacheKey
    {
        public Maybe<int> ContentCultureID { get; init; }

        public Maybe<Guid> ContentCultureGuid { get; init; }

        public Maybe<ContentCulture> ContentCultureLookup { get; init; }
        public string GetCacheKey()
        {
            var contentKey = "";
            if (ContentCultureLookup.TryGetValue(out var valueContent))
            {
                contentKey = $"{valueContent.ContentId}{valueContent.Culture.GetValueOrDefault(string.Empty)}";
            }
            return $"{ContentCultureID.GetValueOrDefault(0)}{contentKey}{ContentCultureGuid.GetValueOrDefault(System.Guid.Empty)}";
        }

        public override int GetHashCode()
        {
            return GetCacheKey().GetHashCode();
        }
    }

    public record PathCultureChannel(string Path, Maybe<string> Culture, Maybe<int> ChannelId);

    public record ContentCulture(int ContentId, Maybe<string> Culture) : ICacheKey
    {
        public string GetCacheKey()
        {
            return $"{ContentId}_{Culture.GetValueOrDefault(string.Empty)}";
        }
    }

    public static class ContentIdentityExtensionMethods
    {
        /// <summary>
        /// Returns the requested identity value (if not present, will retrieve it)
        /// </summary>
        /// <param name="identity"></param>
        /// <param name="identityService"></param>
        /// <returns>The requested identity value, or Failure if it was not there and could not be retrieved by the identity service</returns>
        public static async Task<Result<int>> GetOrRetrieveContentID(this ContentIdentity identity, IIdentityService identityService)
        {
            if (identity.ContentID.TryGetValue(out var value)) {
                return value;
            }
            return (await identityService.HydrateContentIdentity(identity)).TryGetValue(out var hydrated, out var error) && hydrated.ContentID.TryGetValue(out var hydratedValue) ? hydratedValue : Result.Failure<int>(error);
        }

        /// <summary>
        /// Returns the requested identity value (if not present, will retrieve it)
        /// </summary>
        /// <param name="identity"></param>
        /// <param name="identityService"></param>
        /// <returns>The requested identity value, or Failure if it was not there and could not be retrieved by the identity service</returns>
        public static async Task<Result<Guid>> GetOrRetrieveContentGuid(this ContentIdentity identity, IIdentityService identityService)
        {
            if (identity.ContentGuid.TryGetValue(out var value)) {
                return value;
            }
            return (await identityService.HydrateContentIdentity(identity)).TryGetValue(out var hydrated, out var error) && hydrated.ContentGuid.TryGetValue(out var hydratedValue) ? hydratedValue : Result.Failure<Guid>(error);
        }

        /// <summary>
        /// Returns the requested identity value (if not present, will retrieve it)
        /// </summary>
        /// <param name="identity"></param>
        /// <param name="identityService"></param>
        /// <returns>The requested identity value, or Failure if it was not there and could not be retrieved by the identity service</returns>
        public static async Task<Result<string>> GetOrRetrieveContentName(this ContentIdentity identity, IIdentityService identityService)
        {
            if (identity.ContentName.TryGetValue(out var value)) {
                return value;
            }
            return (await identityService.HydrateContentIdentity(identity)).TryGetValue(out var hydrated, out var error) && hydrated.ContentName.TryGetValue(out var hydratedValue) ? hydratedValue : Result.Failure<string>(error);
        }
    }

    public static class ContentCultureIdentityExtensionMethods
    {
        /// <summary>
        /// Returns the requested identity value (if not present, will retrieve it)
        /// </summary>
        /// <param name="identity"></param>
        /// <param name="identityService"></param>
        /// <returns>The requested identity value, or Failure if it was not there and could not be retrieved by the identity service</returns>
        public static async Task<Result<int>> GetOrRetrieveContentCultureID(this ContentCultureIdentity identity, IIdentityService identityService)
        {
            if (identity.ContentCultureID.TryGetValue(out var value)) {
                return value;
            }
            return (await identityService.HydrateContentCultureIdentity(identity)).TryGetValue(out var hydrated, out var error) && hydrated.ContentCultureID.TryGetValue(out var hydratedValue) ? hydratedValue : Result.Failure<int>(error);
        }

        /// <summary>
        /// Returns the requested identity value (if not present, will retrieve it)
        /// </summary>
        /// <param name="identity"></param>
        /// <param name="identityService"></param>
        /// <returns>The requested identity value, or Failure if it was not there and could not be retrieved by the identity service</returns>
        public static async Task<Result<Guid>> GetOrRetrieveContentCultureGuid(this ContentCultureIdentity identity, IIdentityService identityService)
        {
            if (identity.ContentCultureGuid.TryGetValue(out var value)) {
                return value;
            }
            return (await identityService.HydrateContentCultureIdentity(identity)).TryGetValue(out var hydrated, out var error) && hydrated.ContentCultureGuid.TryGetValue(out var hydratedValue) ? hydratedValue : Result.Failure<Guid>(error);
        }

        /// <summary>
        /// Returns the requested identity value (if not present, will retrieve it)
        /// </summary>
        /// <param name="identity"></param>
        /// <param name="identityService"></param>
        /// <returns>The requested identity value, or Failure if it was not there and could not be retrieved by the identity service</returns>
        public static async Task<Result<ContentCulture>> GetOrRetrieveContentCultureLookup(this ContentCultureIdentity identity, IIdentityService identityService)
        {
            if (identity.ContentCultureLookup.TryGetValue(out var value) && value.Culture.HasValue) {
                return value;
            }
            return (await identityService.HydrateContentCultureIdentity(identity)).TryGetValue(out var hydrated, out var error) && hydrated.ContentCultureLookup.TryGetValue(out var hydratedValue) ? hydratedValue : Result.Failure<ContentCulture>(error);
        }

    }
}
