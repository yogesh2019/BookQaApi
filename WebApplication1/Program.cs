using BookQaApi.Services;
using Lucene.Net.Index;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// bind config & services
builder.Services.Configure<BookOptions>(builder.Configuration.GetSection("Book"));
builder.Services.AddSingleton<IPdfService, PdfService>();
builder.Services.AddSingleton<ITextChunker, TextChunker>();

// LuceneService needs the index path
builder.Services.AddSingleton<ILuceneService>(sp => {
    var opts = sp.GetRequiredService<IOptions<BookOptions>>().Value;
    return new LuceneService(opts.IndexDirectory);
});

var app = builder.Build();

// health check
app.MapGet("/ping", () => Results.Ok("pong"));

// extract & chunk endpoints (Phase 1 & 2)
app.MapGet("/chunks", async (IPdfService pdf, ITextChunker chunker, IOptions<BookOptions> opts) =>
{
    var pages = await pdf.ExtractTextAsync(opts.Value.FilePath);
    return Results.Ok(chunker.Chunk(pages));
});

// Phase 3: indexing endpoint
app.MapPost("/index", async (IPdfService pdf,
                             ITextChunker chunker,
                             ILuceneService lucene,
                             IOptions<BookOptions> opts) =>
{
    Console.WriteLine(">>> /index hit");
    var pages = await pdf.ExtractTextAsync(opts.Value.FilePath);
    Console.WriteLine($">>> extracted {pages.Count} pages");
    var chunks = chunker.Chunk(pages);
    Console.WriteLine($">>> chunked into {chunks.Count}");
    lucene.IndexChunks(chunks);
    Console.WriteLine($">>> indexed successfully");
    return Results.Ok(new { Indexed = chunks.Count });
});

app.MapGet("/search", (string q, ILuceneService lucene) =>
{
    // downcast so we can get at the FSDirectory
    var luceneSvc = lucene as LuceneService
                   ?? throw new InvalidOperationException("Unexpected service type");

    // check for an existing index
    if (!DirectoryReader.IndexExists(luceneSvc.Directory))
    {
        return Results.BadRequest(new { error = "No index found—run POST /index first." });
    }
    var results = lucene.Search(q, topK: 5);
    return Results.Ok(results);
});

app.MapGet("/index/status", (ILuceneService lucene) =>
{
    // downcast so we can get at the FSDirectory and count method
    if (lucene is not LuceneService svc)
        return Results.StatusCode(500);

    bool exists = DirectoryReader.IndexExists(svc.Directory);
    int count   = svc.CountIndexedDocs();

    return exists
        ? Results.Ok(new { indexed = true, docCount = count })
        : Results.Ok(new { indexed = false, docCount = 0 });
});

app.Run();


// this is now a simple class with a parameterless ctor
public class BookOptions
{
    public string FilePath { get; set; } = string.Empty!;
    public string IndexDirectory { get; set; }
}
