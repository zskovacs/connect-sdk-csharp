namespace OnePassword.Connect.Sdk;

/// <summary>
/// The base class for interacting with 1Password Connect API.
/// </summary>
public partial class BaseClient
{
    /// <summary>
    /// API paths that are served at the root of the Connect server and must not be prefixed with the API version.
    /// </summary>
    private readonly string[] RootPaths = { "health", "heartbeat", "metrics" };

    /// <summary>
    /// The version-less server URL (e.g. "http://localhost:8080"), used to build root paths that bypass the API version.
    /// </summary>
    private string _serverUrl;

    /// <summary>
    /// Initializes a new instance of the <see cref="BaseClient"/> class.
    /// </summary>
    /// <param name="options">A <see cref="BaseClientOptions"/> instance that defines the configuration settings to use with the client.</param>
    protected BaseClient(BaseClientOptions options)
        : this(httpClient: null, options)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="BaseClient"/> class.
    /// </summary>
    /// <param name="webProxy">Web proxy.</param>
    /// <param name="options">A <see cref="BaseClientOptions"/> instance that defines the configuration settings to use with the client.</param>
    protected BaseClient(IWebProxy webProxy, BaseClientOptions options)
        : this(CreateHttpClientWithWebProxy(webProxy, options), options)
    {
        if(options is null)
            throw new ArgumentNullException(nameof(options));

        _serverUrl = options.BaseUrl;
        BaseUrl = options.BaseUrl + '/' + options.Version + '/';
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="BaseClient"/> class.
    /// </summary>
    /// <param name="httpClient">An optional HTTP client which may me injected in order to facilitate testing.</param>
    /// <param name="options">A <see cref="BaseClientOptions"/> instance that defines the configuration settings to use with the client.</param>
    protected BaseClient(HttpClient httpClient, BaseClientOptions options)
    {
        if(options is null)
            throw new ArgumentNullException(nameof(options));

        _httpClient = httpClient ?? CreateHttpClientWithRetryHandler(options);
        _serverUrl = options.BaseUrl;
        BaseUrl = options.BaseUrl + '/' + options.Version + '/';
    }

    /// <summary>
    /// NSwag extension hook invoked before each request URL is finalized. The Connect server serves
    /// <c>health</c>, <c>heartbeat</c> and <c>metrics</c> at the root rather than under the API version,
    /// so this rebuilds those requests from the version-less server URL.
    /// </summary>
    partial void PrepareRequest(HttpClient client, HttpRequestMessage request, System.Text.StringBuilder urlBuilder)
    {
        if (string.IsNullOrEmpty(_serverUrl))
            return;

        var url = urlBuilder.ToString();

        foreach (var path in RootPaths)
        {
            if (url.EndsWith("/" + path, StringComparison.OrdinalIgnoreCase))
            {
                urlBuilder.Clear();
                urlBuilder.Append(_serverUrl).Append('/').Append(path);
                return;
            }
        }
    }

    private static HttpClient CreateHttpClientWithRetryHandler(BaseClientOptions options)
    {
        var client = new HttpClient(new RetryDelegatingHandler(new HttpClientHandler(), options.ReliabilitySettings));
        client.DefaultRequestHeaders.Authorization = options.Auth;
        return client;
    }

    /// <summary>
    /// Create HttpClient with WebProxy
    /// </summary>
    /// <param name="webProxy">WebProxy object</param>
    /// <param name="options">A <see cref="BaseClientOptions"/> instance that defines the configuration settings to use with the client.</param>
    /// <returns>HttpClient with RetryDelegatingHandler and WebProxy if set.</returns>
    private static HttpClient CreateHttpClientWithWebProxy(IWebProxy webProxy, BaseClientOptions options)
    {
        if (webProxy != null)
        {
            var httpClientHandler = new HttpClientHandler() { Proxy = webProxy, PreAuthenticate = true, UseDefaultCredentials = false, };

            var retryHandler = new RetryDelegatingHandler(httpClientHandler, options.ReliabilitySettings);

            var client = new HttpClient(retryHandler);
            client.DefaultRequestHeaders.Authorization = options.Auth;
            return client;
        }
        else
        {
            return CreateHttpClientWithRetryHandler(options);
        }
    }
}
