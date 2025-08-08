using System;
using System.Collections.Generic;
using System.Linq;

namespace BookQaApi.Services
{
    // A single text chunk with its source page
    public record TextChunk(string Id, int PageNumber, string Text);

    public interface ITextChunker
    {
        List<TextChunk> Chunk(List<PageText> pages, int chunkSize = 300, int overlap = 50);
    }

    public class TextChunker : ITextChunker
    {
        public List<TextChunk> Chunk(List<PageText> pages, int chunkSize = 300, int overlap = 50)
        {
            if (chunkSize <= overlap)
                throw new ArgumentException("chunkSize must be greater than overlap");

            var chunks = new List<TextChunk>();
            int step = chunkSize - overlap;  // guaranteed > 0 by the check above

            foreach (var page in pages)
            {
                // split page text into words
                var words = page.Text
                    .Split(new[] { ' ', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);

                int total = words.Length;
                int idx = 0;

                // for-loop ensures start increases by 'step' each time
                for (int start = 0; start < total; start += step)
                {
                    int length = Math.Min(chunkSize, total - start);
                    var window = words.Skip(start).Take(length);
                    var text = string.Join(' ', window);
                    var id = $"{page.PageNumber}_{idx++}";

                    chunks.Add(new TextChunk(id, page.PageNumber, text));
                }
            }

            return chunks;
        }
    }
}
