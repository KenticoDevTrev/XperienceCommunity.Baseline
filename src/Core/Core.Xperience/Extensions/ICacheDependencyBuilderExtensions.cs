namespace MVCCaching
{
    /// <summary>
    /// Helper Method that allows you to store cache dependencies easily, and also be able to apply them to the IPageRetriever, should NOT inject this but instead declare it since otherwise the cacheKeys will be the same each time.
    /// </summary>
    public static class ICacheDependencyBuilderExtensions
    {
        /// <summary>
        /// Dependency for when a page that a navigation item references is updated
        /// </summary>
        /// <returns></returns>
        public static ICacheDependencyBuilder Navigation(this ICacheDependencyBuilder builder, bool bySite)
        {
            return builder.AddKey(bySite ? $"CustomNavigationClearKey|{builder.SiteName()}" : "CustomNavigationClearKey");
        }

        /// <summary>
        /// Dependency for when a page that a navigation item references is updated
        /// </summary>
        /// <returns></returns>
        public static ICacheDependencyBuilder TranslationKeys(this ICacheDependencyBuilder builder)
        {
            return builder
                .AddKey($"cms.resourcestring|all")
                .AddKey($"cms.resourcetranslation|all");
        }

        public static ICacheDependencyBuilder TranslationKeys(this ICacheDependencyBuilder builder, IEnumerable<string> translationKeys)
        {
            return builder.AddKeys(translationKeys.Select(x => $"cms.resourcestring|byname|{x}"));
        }

        public static bool DependenciesNotTouchedSince(this ICacheDependencyBuilder builder, TimeSpan forThisTime)
        {
            var keys = builder.GetKeys().ToArray();
            string cacheKey = string.Join(",", keys).GetHashCode().ToString();

            // If this is the first time calling with these dependencies to check, then this value will indicate that "yes, it's a new check"
            var firstRunCheckTime = CacheHelper.Cache(cs =>
            {
                return DateTime.Now;
            }, new CacheSettings(525600, cacheKey));
            var firstRun = DateTime.Now.Subtract(firstRunCheckTime).Seconds < 1;

            var lastTouched = CacheHelper.Cache(cs =>
            {
                if (cs.Cached)
                {
                    cs.CacheDependency = CacheHelper.GetCacheDependency(keys);
                }
                // For first run, adjust the time to be before the forThisTime, otherwise the current date
                return firstRun ? DateTime.Now.Subtract(forThisTime) : DateTime.Now;
            }, new CacheSettings(525600, "DependenciesNotTouched", cacheKey));

            // If the last touched time is less than the forThisTime, then it cleared recently and should wait until the forThisTime Buffer to re-cache
            return (DateTime.Now - lastTouched > forThisTime);
        }

        
    }
}