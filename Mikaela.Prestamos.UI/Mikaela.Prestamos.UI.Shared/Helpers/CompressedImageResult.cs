namespace Mikaela.Prestamos.UI.Shared.Helpers
{
    public class CompressedImageResult
    {
        public string Base64 { get; set; } = string.Empty;
        public int Width { get; set; }
        public int Height { get; set; }
        public long Size { get; set; }
    }
}
