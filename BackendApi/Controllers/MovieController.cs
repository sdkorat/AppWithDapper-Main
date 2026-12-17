using Microsoft.AspNetCore.Mvc;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json;
using System.Collections.Generic;
using BackendApi.Models;
using AppWithDapper.ViewModel;
using Microsoft.Extensions.Caching.Memory;

namespace YourNamespace.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class MovieController : ControllerBase
    {
        //you can use (now_playing,popular,top_rated,upcoming(discover/movie))
        private readonly string _apiBaseUrl = "https://api.themoviedb.org/3/movie/popular";
        private readonly string _apiKey = "eyJhbGciOiJIUzI1NiJ9.eyJhdWQiOiI1N2NjZWQ0ZWQ0Y2I3NWQ3ZDNmNGU0N2U0NTcxMWUwNyIsIm5iZiI6MTczNDQxNTA1Mi4wMjIsInN1YiI6IjY3NjExMmNjYmIxNTkwN2NkMzE4OTY0NSIsInNjb3BlcyI6WyJhcGlfcmVhZCJdLCJ2ZXJzaW9uIjoxfQ.vIC2earbmVYBn0-pHNlBOsTpqxOZSGGM1fAazPWVVb8";

        private readonly HttpClient _httpClient;
        private readonly IMemoryCache _cache;

        public MovieController(HttpClient httpClient,IMemoryCache cache)
        {
            _httpClient = httpClient;
            _httpClient.DefaultRequestHeaders.Add("accept", "application/json");
            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {_apiKey}");
            _cache = cache;
        }

        [HttpGet]
        public async Task<ActionResult<List<MovieViewModel>>> GetMovies()
        {
            const string cacheKey = "PopularMovies";
            if (!_cache.TryGetValue(cacheKey, out List<MovieViewModel> allMovies))
            {
                int totalPages = 5;
                int maxRetryAttempts = 5;
                int delayBetweenRetriesMs = 2000;
                allMovies = new List<MovieViewModel>();

                for (int page = 1; page <= totalPages; page++)
                {
                    for (int attempt = 1; attempt <= maxRetryAttempts; attempt++)
                    {
                        try
                        {
                            var response = await _httpClient.GetAsync($"{_apiBaseUrl}?include_adult=false&include_video=false&language=en-US&page={page}&sort_by=popularity.desc");

                            if (response.IsSuccessStatusCode)
                            {
                                var content = await response.Content.ReadAsStringAsync();
                                var movieResponse = JsonConvert.DeserializeObject<MovieResponse>(content);

                                allMovies.AddRange(movieResponse.Results.Select(m => new MovieViewModel
                                {
                                    PosterPath = m.PosterPath,
                                    Title = m.Title,
                                    ReleaseDate = m.ReleaseDate,
                                    Popularity = m.Popularity,
                                    OverView = m.Overview,
                                    BackdropPath = m.BackdropPath
                                }));

                                break;
                            }
                        }
                        catch (HttpRequestException ex)
                        {
                            Console.WriteLine($"Page {page}, Attempt {attempt}: HttpRequestException - {ex.Message}");
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"Page {page}, Attempt {attempt}: Exception - {ex.Message}");
                        }

                        if (attempt < maxRetryAttempts)
                        {
                            await Task.Delay(delayBetweenRetriesMs);
                        }
                    }
                }

                if (allMovies.Any())
                {
                    var cacheOptions = new MemoryCacheEntryOptions
                    {
                        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30),
                        SlidingExpiration = TimeSpan.FromMinutes(10)
                    };

                    _cache.Set(cacheKey, allMovies, cacheOptions);
                }
                else
                {
                    return StatusCode(500, "Failed to fetch data from the API after multiple retries.");
                }
            }

            return Ok(allMovies);
        }

    }

}
