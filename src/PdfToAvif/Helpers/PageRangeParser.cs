namespace PdfToAvif.Helpers;

public static class PageRangeParser
{
    public static List<int> Parse(string input, int totalPages)
    {
        if (string.IsNullOrWhiteSpace(input))
            throw new ArgumentException("El rango de páginas está vacío. Especifique páginas a convertir (por ejemplo: 1-3).");

        var result = new HashSet<int>();
        string[] segments = input.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        foreach (var segment in segments)
        {
            if (segment.Contains('-'))
            {
                var parts = segment.Split('-', StringSplitOptions.TrimEntries);
                if (parts.Length != 2 || !int.TryParse(parts[0], out int start) || !int.TryParse(parts[1], out int end))
                    throw new FormatException($"El rango '{segment}' no es válido.");

                if (start > end) (start, end) = (end, start);

                for (int i = start; i <= end; i++)
                {
                    if (i < 1 || i > totalPages)
                        throw new ArgumentOutOfRangeException($"La página {i} está fuera del rango válido (1-{totalPages}).");
                    result.Add(i);
                }
            }
            else
            {
                if (!int.TryParse(segment, out int page))
                    throw new FormatException($"El valor '{segment}' no es un número válido.");

                if (page < 1 || page > totalPages)
                    throw new ArgumentOutOfRangeException($"La página {page} está fuera del rango válido (1-{totalPages}).");

                result.Add(page);
            }
        }

        return result.OrderBy(x => x).ToList();
    }
}
