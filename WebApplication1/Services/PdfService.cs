using System.Collections.Generic;
using System.Threading.Tasks;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace BookQaApi.Services
{
    public interface IPdfService
    {
        Task<List<PageText>> ExtractTextAsync(string filePath);
    }

    public class PdfService : IPdfService
    {
        public Task<List<PageText>> ExtractTextAsync(string filePath)
        {
            var pages = new List<PageText>();
            using var document = PdfDocument.Open(filePath);
            foreach (var page in document.GetPages())
            {
                var text = ContentOrderTextExtractor.GetText(page);
                pages.Add(new PageText(page.Number, text));
            }
            return Task.FromResult(pages);
        }
    }

    public record PageText(int PageNumber, string Text);
}
