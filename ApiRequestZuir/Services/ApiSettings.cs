namespace ApiRequestZuir.Services;

public class ApiSettings
{
    public const string SectionName = "ApiSettings";

    public string BaseUrl { get; set; } = string.Empty;
    public string TipoMovimientoEndpoint { get; set; } = string.Empty;
}
