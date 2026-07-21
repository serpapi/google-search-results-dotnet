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
  public class GoogleSearch : SerpApiSearch
  {

    public GoogleSearch(Hashtable parameter, String apiKey) : base(parameter, apiKey, SerpApiSearch.GOOGLE_ENGINE) { }

    public GoogleSearch(String apiKey) : base(new Hashtable(), apiKey, SerpApiSearch.GOOGLE_ENGINE) { }

    /*
     * Get list of location using Location API
     */
    public JArray GetLocation(string location, int limit)
    {
      string buffer = getRawResult("/locations.json", "location=" + Uri.EscapeDataString(location) + "&limit=" + limit, false);
      return JArray.Parse(buffer);
    }

    /*
     * Get list of location using Location API asynchronously
     */
    public async Task<JArray> GetLocationAsync(string location, int limit, CancellationToken cancellationToken = default)
    {
      string buffer = await GetRawAsync("/locations.json", "location=" + Uri.EscapeDataString(location) + "&limit=" + limit, cancellationToken).ConfigureAwait(false);
      return JArray.Parse(buffer);
    }
  }
}