namespace Domain.Models.Dto.Response.Producto
{
    public class PaisesResponse
    {
        public string? Name { get; set; }
        public string? Alpha2Code { get; set; }
        public FlagsResponse? Flags { get; set; }
        public TranslationsResponse? Translations { get; set; }

    }

    public class FlagsResponse
    {
        public string? Png { get; set; }
        public string? Svg { get; set; }
    }

    public class TranslationsResponse
    {
        public string? Es { get; set; }
    }
}
