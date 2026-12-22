namespace Core.Models
{
    public record PageIdentity : ICacheKey
    {
        /// <summary>
        /// Primary Constructor
        /// </summary>
        public PageIdentity(string name, string alias, int pageID, Guid pageGuid, int contentID, string contentName, Guid contentGuid, int contentCultureID, Guid contentCultureGuid, string path, string culture, string relativeUrl, string absoluteUrl, int level, int channelID, string pageType)
        {
            Name = name;
            Alias = alias;
            PageID = pageID;
            ContentID = contentID;
            PageGuid = pageGuid;
            ContentGuid = contentGuid;
            ContentName = contentName;
            ContentCultureID = contentCultureID;
            ContentCultureGuid = contentCultureGuid;
            Path = path;
            RelativeUrl = relativeUrl;
            AbsoluteUrl = absoluteUrl;
            PageLevel = level;
            ChannelID = channelID;
            PageType = pageType;
            Culture = culture;
        }
        
        /// <summary>
        /// The Name of the page (tree)
        /// </summary>
        public string Name { get; init; }

        /// <summary>
        /// The Code Name of the page (tree)
        /// </summary>
        public string Alias { get; init; }

        /// <summary>
        /// The path of the page (tree)
        /// </summary>
        public string Path { get; init; }

        /// <summary>
        /// Relative URL of the page, no tilde at beginning
        /// </summary>
        public string RelativeUrl { get; init; }

        /// <summary>
        /// Absolute URL of the page
        /// </summary>
        public string AbsoluteUrl { get; init; }

        /// <summary>
        /// The Channel this page identity belongs to.
        /// </summary>
        public int ChannelID { get; init; }

        /// <summary>
        /// The code name of the type the page is
        /// </summary>
        public string PageType { get; init;  }

        /// <summary>
        /// Nesting level of the page (tree)
        /// </summary>
        public int PageLevel { get; init; }

        /// <summary>
        /// Page's identity (tree)
        /// </summary>
        public int PageID { get; init; }

        /// <summary>
        /// The Page's guid identity (tree)
        /// </summary>
        public Guid PageGuid { get; init; }

        /// <summary>
        /// The Content's identity (data, culture agnostic)
        /// </summary>
        public int ContentID { get; init; }

        /// <summary>
        /// The Content's Code Name (data, culture agnostic)
        /// </summary>
        public string ContentName { get; init; }

        /// <summary>
        /// The Content's guid identity (data, culture agnostic)
        /// </summary>
        public Guid ContentGuid { get; init; }

        /// <summary>
        /// The Content's identity (data, culture specific)
        /// </summary>
        public int ContentCultureID { get; init; }

        /// <summary>
        /// The Content's guid identity (data, culture specific)
        /// </summary>
        public Guid ContentCultureGuid { get; init; }


        public string Culture { get; init; }

        public ContentIdentity ContentIdentity
        {
            get
            {
                return new ContentIdentity()
                {
                    ContentID = ContentID,
                    ContentGuid = ContentGuid,
                    ContentName = (Path.Split("/", StringSplitOptions.RemoveEmptyEntries).Last() ?? string.Empty).AsNullOrWhitespaceMaybe()
                };
            }
        }

        public ContentCultureIdentity ContentCultureIdentity
        {
            get
            {
                return new ContentCultureIdentity()
                {
                    ContentCultureID = ContentCultureID,
                    ContentCultureGuid = ContentCultureGuid,
                };
            }
        }

        public TreeIdentity TreeIdentity
        {
            get
            {
                return new TreeIdentity()
                {
                    PageID = PageID,
                    PageGuid = PageGuid,
                    PathChannelLookup = new PathChannel(Path: Path, ChannelId: ChannelID)
                };
            }
        }

        public TreeCultureIdentity TreeCultureIdentity
        {
            get
            {
                return new TreeCultureIdentity(Culture)
                {
                    PageID = PageID,
                    PageGuid = PageGuid,
                    PathChannelLookup = new PathChannel(Path: Path, ChannelId: ChannelID)
                };
            }
        }

        

        public string GetCacheKey()
        {
            return $"contentculture-{ContentCultureGuid}";
        }

        /// <summary>
        /// Returns an empty Page Identity with empty Guids and 0 valued ids.
        /// </summary>
        /// <returns></returns>
        public static PageIdentity Empty()
        {
            return new PageIdentity("", "", 0, Guid.Empty, 0, "", Guid.Empty, 0, Guid.Empty, "/", "en-US", "/", "/", 0, 0, string.Empty);
        }

        /// <summary>
        /// Returns a page Identity with random Content/Content Culture/Web Page Guids
        /// </summary>
        /// <returns></returns>
        public static PageIdentity Random()
        {
            return new PageIdentity("", "", 0, Guid.NewGuid(), 0, "", Guid.NewGuid(), 0, Guid.NewGuid(), "/", "en-US", "/", "/", 0, 0, string.Empty);
        }
    }

    public record PageIdentity<T> : PageIdentity
    {
        public PageIdentity(string name, string alias, int pageID, Guid pageGuid, int contentID, string contentName, Guid contentGuid, int contentCultureID, Guid contentCultureGuid, string path, string culture, string relativeUrl, string absoluteUrl, int level, int channelID, string pageType, T data) : base(name, alias, pageID, pageGuid, contentID, contentName, contentGuid, contentCultureID, contentCultureGuid, path, culture, relativeUrl, absoluteUrl, level, channelID, pageType)
        {
            Data = data;
        }

        public PageIdentity(T data, PageIdentity pageIdentity) : base(pageIdentity)
        {
            Data = data;
        }

        /// <summary>
        /// Typed page data
        /// </summary>
        public T Data { get; init; }
    }
}
