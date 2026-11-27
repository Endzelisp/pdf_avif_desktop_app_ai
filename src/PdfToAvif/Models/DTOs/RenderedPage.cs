namespace PdfToAvif.Models.DTOs;

public class RenderedPage
{
    /// <summary>
    /// Píxeles en orden BGRx (32 bpp, cuarto byte sin uso). El codificador lo
    /// interpreta como BGRA ignorando el canal alfa.
    /// </summary>
    public byte[] Pixels { get; set; } = Array.Empty<byte>();
    public int Width { get; set; }
    public int Height { get; set; }
}
