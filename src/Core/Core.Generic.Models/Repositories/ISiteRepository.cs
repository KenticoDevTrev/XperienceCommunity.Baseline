namespace Core.Repositories
{
    public interface ISiteRepository
    {

        /// <summary>
        /// Gets the ChannelID for the given channel name.
        /// </summary>
        /// <param name="channelName"></param>
        /// <returns></returns>
        Maybe<int> GetChannelID(string? channelName = null);

        /// <summary>
        /// Gets the current Channel Code Name (if there is a website context, there will always be in KX13, but not always in XbyK)
        /// </summary>
        /// <returns></returns>
        Maybe<string> CurrentWebsiteChannelName();

        /// <summary>
        /// Gets the current Channel Display Name (if there is a website context, there will always be in KX13, but not always in XbyK)
        /// </summary>
        /// <returns>The Site Name</returns>
        Maybe<string> CurrentWebsiteChannelDisplayName();


        /// <summary>
        /// Gets the current Channel ID (if there is a website context, there will always be in KX13, but not always in XbyK)
        /// </summary>
        /// <returns></returns>
        Maybe<int> CurrentWebsiteChannelID();

        /// <summary>
        /// Gets the current channel name by the ChannelID (NOT WebsiteChannelID)
        /// 
        /// Synchronous as cached and rarely changes but referenced a lot in requests.
        /// </summary>
        /// <param name="channelID">The Channel ID (or SiteID for KX13)</param>
        /// <returns>The ChannelName if found, string.empty if not, not doing a Maybe<string> on this because this is usually used to for translating references an no content would have a ChannelID that no longer exists.</returns>
        string ChannelNameById(int channelID);
	}
}