using Lucene.Net.Util;
using Lucene.Net.Analysis.Standard;
using Lucene.Net.Store;
using Lucene.Net.Index;
using Lucene.Net.Documents;
using Lucene.Net.QueryParsers.Classic;
using System.IO;
using Lucene.Net.Search;


namespace BookQaApi.Services
{
    public record SearchResult(string Id, int PageNumber, string Text, float Score);

    public interface ILuceneService
    {
        void IndexChunks(IEnumerable<TextChunk> chunks);
        List<SearchResult> Search(string query, int topK = 5);
    }

    public class LuceneService : ILuceneService, IDisposable
    {
        private const LuceneVersion VERSION = LuceneVersion.LUCENE_48;
        private readonly FSDirectory _dir;
        private readonly StandardAnalyzer _analyzer;
        private readonly IndexWriter _writer;
        // in LuceneService, add a public property:
        public FSDirectory Directory => _dir;

        public LuceneService(string indexPath)
        {
            System.IO.Directory.CreateDirectory(indexPath);
            _dir = FSDirectory.Open(indexPath);
            _analyzer = new StandardAnalyzer(VERSION);
            var config = new IndexWriterConfig(VERSION, _analyzer)
            {
                OpenMode = OpenMode.CREATE // wipes and rebuilds on each run
            };
            _writer = new IndexWriter(_dir, config);
        }
        public int CountIndexedDocs()
        {
            if (!DirectoryReader.IndexExists(_dir))
                return 0;

            using var reader = DirectoryReader.Open(_dir);
            return reader.NumDocs;
        }

        public void IndexChunks(IEnumerable<TextChunk> chunks)
        {
            // clear existing index
            _writer.DeleteAll();

            foreach (var chunk in chunks)
            {
                var doc = new Document
                {
                    new StringField("id",        chunk.Id,          Field.Store.YES),
                    new Int32Field("pageNum",    chunk.PageNumber,  Field.Store.YES),
                    new TextField("text",        chunk.Text,        Field.Store.YES)
                };
                _writer.AddDocument(doc);
            }

            _writer.Flush(triggerMerge: false, applyAllDeletes: false);
        }

        public List<SearchResult> Search(string query, int topK = 5)
        {
            using var reader = DirectoryReader.Open(_dir);
            var searcher = new IndexSearcher(reader);

            var parser = new QueryParser(VERSION, "text", _analyzer);
            var q = parser.Parse(QueryParser.Escape(query));

            var hits = searcher.Search(q, topK).ScoreDocs;

            return hits
                .Select(hit => {
                    var d = searcher.Doc(hit.Doc);
                    return new SearchResult(
                        d.Get("id"),
                        d.GetField("pageNum").GetInt32Value() ?? 0,
                        d.Get("text"),
                        hit.Score
                    );
                })
                .ToList();
        }

        public void Dispose()
        {
            _writer?.Dispose();
            _analyzer?.Dispose();
            _dir?.Dispose();
        }
    }
}
