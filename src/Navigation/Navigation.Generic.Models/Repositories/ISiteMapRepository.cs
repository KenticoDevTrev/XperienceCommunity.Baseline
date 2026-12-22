namespace Navigation.Repositories
{
    public interface ISiteMapRepository
    {
        /// <summary>
        /// Gets the Site map nodes using default settings.  In Kentico this is through the 
        /// </summary>
        /// <returns></returns>
        Task<IEnumerable<SitemapNode>> GetSiteMapUrlSetAsync();
    }
}