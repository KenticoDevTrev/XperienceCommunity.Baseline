using CMS.ContentEngine;
using CMS.Core;
using Core.Models;
using CSharpFunctionalExtensions;
using Kentico.Xperience.Lucene.Core.Indexing;
using Kentico.Xperience.Lucene.Core.Search;
using Lucene.Net.Documents;
using Lucene.Net.Search;
using Microsoft.AspNetCore.Http;
using Search.IndexStrategies;
using Search.Library.Xperience.Lucene.Services;
using Search.Models;
using System.Security.Claims;

namespace Search.Repositories.Implementations
{
    public class LuceneSearchRepository(ILuceneIndexManager luceneIndexManager,
        ILuceneSearchService luceneSearchService,
        IBaselineSearchLuceneCustomizations baselineSearchLuceneCustomizations,
        IEventLogService eventLogService,
        IHttpContextAccessor httpContextAccessor) : ISearchRepository
    {
        private readonly ILuceneIndexManager _luceneIndexManager = luceneIndexManager;
        private readonly ILuceneSearchService _luceneSearchService = luceneSearchService;
        private readonly IBaselineSearchLuceneCustomizations _baselineSearchLuceneCustomizations = baselineSearchLuceneCustomizations;
        private readonly IEventLogService _eventLogService = eventLogService;
        private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;

        public async Task<SearchResponse> Search(string searchValue, IEnumerable<string> indexes, int page, int pageSize)
        {
            return indexes.Count() switch {
                0 => new SearchResponse(),
                _ => await SearchInternalMultipleIndexes(searchValue, indexes, page, pageSize),
            };
        }

        private async Task<SearchResponse> SearchInternalMultipleIndexes(string searchValue, IEnumerable<string> indexes, int page, int pageSize)
        {
            int MAX_RESULTS = 1000;
            var combinedItems = new List<CombinedDocWithScoreAndIndexAndPermissions>();
            var indexDocIdKeyToDoc = new Dictionary<string, Document>();
            int totalHits = 0;
            foreach (var indexName in indexes) {
                var index = _luceneIndexManager.GetIndex(indexName);
                if (index == null) {
                    _eventLogService.LogWarning("LuceneSearchRepository", "IndexMissing", eventDescription: $"Index {indexName} requested in code but not found, please create this Lucene index!");
                    continue;
                }
                var query = await _baselineSearchLuceneCustomizations.GetTermQuery(searchValue ?? string.Empty, index);
                combinedItems.AddRange( _luceneSearchService.UseSearcher(index, (searcher) => {
                    var results = searcher.Search(query, MAX_RESULTS);
                    totalHits += results.TotalHits;
                    var items = new List<CombinedDocWithScoreAndIndexAndPermissions>();
                    foreach(var scoreDoc in results.ScoreDocs) {
                        items.Add(ToCombinedDocWithScoreAndIndexWithPermissions(new CombinedDocWithScoreAndIndex(searcher.Doc(scoreDoc.Doc), scoreDoc, indexName)));
                    }
                    return items;
                }));
            }

            // Filter out items not authorized.
            var userRoles = _httpContextAccessor.HttpContext?.User?.Claims.Where(x => x.Type == ClaimTypes.Role).Select(x => x.Value).ToArray() ?? [];
            var isAuthenticated = _httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated ?? false;
            var authorizedSearchItems = combinedItems.Where(x => !x.IsSecure || (x.IsSecure && isAuthenticated && (!x.Roles.Any() || x.Roles.Intersect(userRoles, StringComparer.OrdinalIgnoreCase).Any()))).Select(x => x.Model);

            var allScoreDocs = authorizedSearchItems.OrderByDescending(x => x.ScoreDoc.Score).ToArray();

            pageSize = Math.Max(1, pageSize);
            page = Math.Max(1, page);

            int offset = pageSize * (page - 1);
            int limit = pageSize;

            // get additional info from topDocs
            var docsWithPosition = new List<ScoreDocWithIndexAndPosition>();
            for (var i = 0; i < allScoreDocs.Length; i++) {
                docsWithPosition.Add(new ScoreDocWithIndexAndPosition(
                    ScoreDoc: allScoreDocs[i].ScoreDoc,
                    Doc: allScoreDocs[i].Doc,
                    Position: i,
                    IndexName: allScoreDocs[i].IndexName));
            }

            var items = docsWithPosition
                    .Skip(offset)
                    .Take(limit)
                    .Select(d => MapToSearchItem(d, d.Doc, d.IndexName))
                    .ToList();

            return new SearchResponse() {
                Items = items,
                TotalPossible = totalHits,
                HighlightedWords = [], // not supported
                HighlightRegex = Maybe.None // not supported
            };

            /*
            This is the recommended model if you are doing your own.
            return new LuceneSearchResultModel<SearchItem> {
                Query = searchValue ?? string.Empty,
                Page = page,
                PageSize = pageSize,
                TotalPages = totalHits <= 0 ? 0 : ((totalHits - 1) / pageSize) + 1,
                TotalHits = totalHits,
                Hits = docsWithPosition
                    .Skip(offset)
                    .Take(limit)
                    .Select(d => MapToSearchItem(d, indexToSearcher[d.IndexName].Doc(d.ScoreDoc.Doc), d.IndexName))
                    .ToList();,
            };
            */

        }

        private static CombinedDocWithScoreAndIndexAndPermissions ToCombinedDocWithScoreAndIndexWithPermissions(CombinedDocWithScoreAndIndex CombinedItem)
        {
            var Doc = CombinedItem.Doc;
            return new CombinedDocWithScoreAndIndexAndPermissions(
                Model: CombinedItem,
                IsSecure: bool.TryParse(Doc.Get(nameof(ContentItemFields.ContentItemIsSecured)), out bool secureValue) && secureValue,
                Roles: (Doc.Get(nameof(ContentItemFields.ContentItemRequiredMemberRoleNames)) ?? "").Split(";".ToCharArray(), StringSplitOptions.RemoveEmptyEntries)
                );
        }

        private record ScoreDocWithIndexAndPosition(ScoreDoc ScoreDoc, Document Doc, int Position, string IndexName);

        private record CombinedDocWithScoreAndIndex(Document Doc, ScoreDoc ScoreDoc, string IndexName);

        private record CombinedDocWithScoreAndIndexAndPermissions(CombinedDocWithScoreAndIndex Model, bool IsSecure, IEnumerable<string> Roles);


        private static SearchItem MapToSearchItem(ScoreDocWithIndexAndPosition scoreDoc, Document doc, string index) => new(
            documentExtensions: string.Empty,
            image: doc.Get(nameof(PageMetaData.Thumbnail)),
            content: doc.Get(BaselineBaseMetadataIndexingStrategy.CRAWLER_CONTENT_FIELD_NAME),
            created: DateTime.TryParse(doc.Get("Created"), out var createdDate) ? createdDate : DateTime.MinValue,
            title: doc.Get(nameof(PageMetaData.Title)),
            index: index,
            maxScore: scoreDoc.ScoreDoc.Score,
            position: scoreDoc.Position,
            score: scoreDoc.ScoreDoc.Score,
            type: doc.Get("ContentType"),
            id: doc.Get("Id"),
            absScore: scoreDoc.ScoreDoc.Score
            ) {
            IsPage = true,
            PageUrl = doc.Get(nameof(PageMetaData.CanonicalUrl)).AsNullOrWhitespaceMaybe()
        };
    }
}
