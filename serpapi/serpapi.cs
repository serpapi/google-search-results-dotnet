using System;
using System.Net.Http;
using Newtonsoft.Json.Linq;
using System.Collections;
using System.Threading;
using System.Threading.Tasks;
using System.Text.RegularExpressions;

/***
 * Client for SerpApi.com
 */
namespace SerpApi
{
  public class SerpApiSearch
  {
    public const string GOOGLE_ENGINE = "google";
    public const string BAIDU_ENGINE = "baidu";
    public const string BING_ENGINE = "bing";
    public const string YAHOO_ENGINE = "yahoo";
    public const string YANDEX_ENGINE = "yandex";
    public const string EBAY_ENGINE = "ebay";

    const string JSON_FORMAT = "json";

    const string HTML_FORMAT = "html";

    const string HOST = "https://serpapi.com";

    // contextual parameter provided to SerpApi
    public Hashtable parameterContext;

    // secret api key
    private string apiKeyContext;

    // search engine: google (default) or bing
    private string engineContext;

    // Core HTTP search
    public HttpClient client;

    public SerpApiSearch(string apiKey, string engine = GOOGLE_ENGINE)
    {
      initialize(new Hashtable(), apiKey, engine);
    }

    public SerpApiSearch(Hashtable parameter, string apiKey, string engine = GOOGLE_ENGINE)
    {
      initialize(parameter, apiKey, engine);
    }

    private void initialize(Hashtable parameter, string apiKey, string engine)
    {
      // assign query parameter
      this.parameterContext = parameter;

      // store ApiKey
      this.apiKeyContext = apiKey;

      // set search engine
      this.engineContext = engine;

      // initialize clean
      this.client = new HttpClient();

      // set default timeout to 60s
      this.setTimeoutSeconds(60);
    }

    /***
     * Set HTTP timeout in seconds
     */
    public void setTimeoutSeconds(int seconds)
    {
      this.client.Timeout = TimeSpan.FromSeconds(seconds);
    }

    /***
     * Get Json result
     */
    public JObject GetJson()
    {
      return getJsonResult("/search.json", GetParameter(true));
    }

    /***
     * Get Json result asynchronously
     */
    public Task<JObject> GetJsonAsync(CancellationToken cancellationToken = default)
    {
      return getJsonResultAsync("/search.json", GetParameter(true), cancellationToken);
    }

    /***
     * Get search archive for JSON results
     */
    public JObject GetSearchArchiveJson(string searchId)
    {
      return getJsonResult("/searches/" + searchId + ".json", GetParameter(true));
    }

    /***
     * Get search archive for JSON results asynchronously
     */
    public Task<JObject> GetSearchArchiveJsonAsync(string searchId, CancellationToken cancellationToken = default)
    {
      return getJsonResultAsync("/searches/" + searchId + ".json", GetParameter(true), cancellationToken);
    }

    /***
     * Get search HTML results
     */
    public string GetHtml()
    {
      return getRawResult("/search", GetParameter(false), false);
    }

    /***
     * Get search HTML results asynchronously
     */
    public Task<string> GetHtmlAsync(CancellationToken cancellationToken = default)
    {
      return createQuery("/search", GetParameter(false), false, cancellationToken);
    }

    /***
     * Get account information
     */
    public JObject GetAccount()
    {
      return getJsonResult("/account", GetParameter(true));
    }

    /***
     * Get account information asynchronously
     */
    public Task<JObject> GetAccountAsync(CancellationToken cancellationToken = default)
    {
      return getJsonResultAsync("/account", GetParameter(true), cancellationToken);
    }

    public string getRawResult(string uri, string parameter, bool jsonEnabled)
    {
      // run the asynchronous HTTP query and block until it completes.
      // GetAwaiter().GetResult() (unlike Task.Result) rethrows the original
      // exception instead of wrapping it in an AggregateException.
      return createQuery(uri, parameter, jsonEnabled, CancellationToken.None).GetAwaiter().GetResult();
    }

    /***
     * Get raw (non-JSON-parsed) result asynchronously. Used by subclasses.
     */
    protected Task<string> GetRawAsync(string uri, string parameter, CancellationToken cancellationToken = default)
    {
      return createQuery(uri, parameter, false, cancellationToken);
    }

    public JObject getJsonResult(string uri, string parameter)
    {
      return parseJson(getRawResult(uri, parameter, true));
    }

    private async Task<JObject> getJsonResultAsync(string uri, string parameter, CancellationToken cancellationToken)
    {
      string buffer = await createQuery(uri, parameter, true, cancellationToken).ConfigureAwait(false);
      return parseJson(buffer);
    }

    private JObject parseJson(string buffer)
    {
      // parse json response (ignore http response status)
      JObject data = JObject.Parse(buffer);
      // report error if something went wrong
      if (data.ContainsKey("error"))
      {
        throw new SerpApiSearchException(data.GetValue("error").ToString());
      }
      return data;
    }

    // Convert parmaterContext into URL request.
    // 
    // note:
    //  - C# URL encoding is pretty buggy and the API provides method which are not functional.
    //  - System.Web.HttpUtility.UrlEncode breaks if apply the full URL
    ///
    public string GetParameter(bool jsonEnabled)
    {
      string s = "";
      foreach (DictionaryEntry entry in this.parameterContext)
      {
        if (s != "")
        {
          s += "&";
        }
        // encode each value in case of special character
        s += entry.Key + "=" + System.Web.HttpUtility.UrlEncode((string)entry.Value, System.Text.Encoding.UTF8);
      }

      // append output format
      s += "&output=" + (jsonEnabled ? JSON_FORMAT : HTML_FORMAT);

      // append source language
      s += "&source=dotnet";

      // append api_key
      if (IsApiKeySet())
      {
        s += "&api_key=" + apiKeyContext;
      }
      return s;
    }

    /***
     * @return true when apiKey was set
     */
    public bool IsApiKeySet()
    {
      return this.apiKeyContext != null;
    }

    /***
     * Close socket connection associated to HTTP search
     */
    public void Close()
    {
      this.client.Dispose();
    }

    private async Task<string> createQuery(string uri, string parameter, bool jsonEnabled, CancellationToken cancellationToken)
    {
      // build url
      String url = HOST + uri + "?" + parameter;
      // display url for debug: 
      //Console.WriteLine("url: " + url);
      try
      {
        HttpResponseMessage response = await this.client.GetAsync(url, cancellationToken).ConfigureAwait(false);
        var content = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        // return raw JSON
        if (jsonEnabled)
        {
          response.Dispose();
          return content;
        }
        // HTML response or other
        if (response.IsSuccessStatusCode)
        {
          response.Dispose();
          return content;
        }
        else
        {
          response.Dispose();
          throw new SerpApiSearchException("Http request fail: " + content);
        }
      }
      catch (SerpApiSearchException)
      {
        throw;
      }
      catch (OperationCanceledException)
      {
        // let cancellation flow to the caller untouched
        throw;
      }
      catch (Exception ex)
      {
        // wrap HTTP issues while preserving the original exception
        throw new SerpApiSearchException("Http request failed: " + ex.Message, ex);
      }
    }
  }

  public class SerpApiSearchException : Exception
  {
    public SerpApiSearchException(string message) : base(message) { }
    public SerpApiSearchException(string message, Exception innerException) : base(message, innerException) { }
  }

}
