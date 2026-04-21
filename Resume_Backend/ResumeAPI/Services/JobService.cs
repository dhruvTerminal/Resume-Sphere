using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;
using ResumeAPI.DTOs;

namespace ResumeAPI.Services;

public class JobService : IJobService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _config;
    private readonly ILogger<JobService> _logger;
    private readonly IMemoryCache _cache;

    public JobService(HttpClient httpClient, IConfiguration config, ILogger<JobService> logger, IMemoryCache cache)
    {
        _httpClient = httpClient;
        _config = config;
        _logger = logger;
        _cache = cache;
    }

    public async Task<List<JobDto>> SearchJobsAsync(string? query, string? category = null, int count = 10)
    {
        var appId = _config["Adzuna:AppId"];
        var appKey = _config["Adzuna:AppKey"];
        var countryCode = (_config["Adzuna:CountryCode"] ?? "gb").Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(appId) || string.IsNullOrWhiteSpace(appKey))
        {
            _logger.LogWarning("Adzuna credentials are not configured. Returning an empty live jobs result.");
            return new List<JobDto>();
        }

        var normalizedQuery = query?.Trim() ?? string.Empty;
        var normalizedCategory = category?.Trim() ?? string.Empty;
        var cacheKey = $"jobs::{countryCode}::{normalizedQuery}::{normalizedCategory}::{count}";

        if (_cache.TryGetValue(cacheKey, out List<JobDto>? cachedJobs) && cachedJobs is not null)
        {
            return cachedJobs;
        }

        try
        {
            var requestUri = BuildRequestUri(countryCode, appId, appKey, normalizedQuery, normalizedCategory, count);
            using var response = await _httpClient.GetAsync(requestUri);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Adzuna API returned {StatusCode} for query '{Query}' and category '{Category}'.",
                    response.StatusCode, normalizedQuery, normalizedCategory);
                return new List<JobDto>();
            }

            await using var contentStream = await response.Content.ReadAsStreamAsync();
            var adzunaResponse = await JsonSerializer.DeserializeAsync<AdzunaResponse>(
                contentStream,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            var jobs = (adzunaResponse?.Results ?? new List<AdzunaResult>())
                .Select(result => MapJob(result, normalizedQuery, normalizedCategory))
                .Where(job => !string.IsNullOrWhiteSpace(job.Title) && !string.IsNullOrWhiteSpace(job.JobUrl))
                .Take(count)
                .ToList();

            _cache.Set(cacheKey, jobs, TimeSpan.FromMinutes(15));
            return jobs;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching jobs from Adzuna for query '{Query}' and category '{Category}'.",
                normalizedQuery, normalizedCategory);
            return new List<JobDto>();
        }
    }

    public async Task<List<CompanyDto>> GetFeaturedCompaniesAsync(string? category = null)
    {
        var jobs = await SearchJobsAsync(category, category, 25);

        if (jobs.Count == 0 && !string.IsNullOrWhiteSpace(category))
        {
            jobs = await SearchJobsAsync(category, null, 25);
        }

        return jobs
            .Where(job => !string.IsNullOrWhiteSpace(job.CompanyName))
            .GroupBy(job => job.CompanyName.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(group => new CompanyDto
            {
                Name = group.First().CompanyName,
                Description = BuildCompanyDescription(group.ToList()),
                ActiveOpenings = group.Count(),
                Website = string.Empty,
                LogoUrl = string.Empty,
                CommonSkills = ExtractCommonSkills(group.ToList())
            })
            .OrderByDescending(company => company.ActiveOpenings)
            .ThenBy(company => company.Name)
            .Take(8)
            .ToList();
    }

    public async Task<CompanyDto?> GetCompanyDetailsAsync(string companyName)
    {
        if (string.IsNullOrWhiteSpace(companyName))
        {
            return null;
        }

        var jobs = await SearchJobsAsync(companyName, null, 20);
        var matchingJobs = jobs
            .Where(job => string.Equals(job.CompanyName, companyName, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (matchingJobs.Count == 0)
        {
            return null;
        }

        return new CompanyDto
        {
            Name = matchingJobs.First().CompanyName,
            Description = BuildCompanyDescription(matchingJobs),
            ActiveOpenings = matchingJobs.Count,
            Website = string.Empty,
            LogoUrl = string.Empty,
            CommonSkills = ExtractCommonSkills(matchingJobs)
        };
    }

    private static string BuildRequestUri(string countryCode, string appId, string appKey, string query, string category, int count)
    {
        var parameters = new List<string>
        {
            $"app_id={Uri.EscapeDataString(appId)}",
            $"app_key={Uri.EscapeDataString(appKey)}",
            $"results_per_page={count}",
            "content-type=application/json"
        };

        if (!string.IsNullOrWhiteSpace(query))
        {
            parameters.Add($"what={Uri.EscapeDataString(query)}");
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            parameters.Add($"category={Uri.EscapeDataString(category.ToLowerInvariant())}");
        }

        return $"https://api.adzuna.com/v1/api/jobs/{countryCode}/search/1?{string.Join("&", parameters)}";
    }

    private static JobDto MapJob(AdzunaResult result, string query, string category)
    {
        var title = StripHtml(result.Title);
        var description = StripHtml(result.Description);
        var companyName = result.Company?.DisplayName?.Trim() ?? string.Empty;
        var location = result.Location?.DisplayName?.Trim() ?? string.Empty;

        return new JobDto
        {
            Id = string.IsNullOrWhiteSpace(result.Id) ? Guid.NewGuid().ToString() : result.Id,
            Title = title,
            CompanyName = companyName,
            Location = location,
            Description = description,
            JobUrl = result.RedirectUrl?.Trim() ?? string.Empty,
            SalaryMin = result.SalaryMin,
            SalaryMax = result.SalaryMax,
            Category = string.IsNullOrWhiteSpace(category) ? InferCategory(title, description) : category,
            CreatedAt = DateTime.TryParse(result.Created, out var createdAt) ? createdAt : DateTime.UtcNow,
            MatchScore = CalculateMatchScore(query, category, title, description)
        };
    }

    private static int CalculateMatchScore(string query, string category, string title, string description)
    {
        var tokens = (query + " " + category)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(token => token.ToLowerInvariant())
            .Distinct()
            .ToList();

        if (tokens.Count == 0)
        {
            return 0;
        }

        var haystack = $"{title} {description}".ToLowerInvariant();
        var matchedTokens = tokens.Count(token => haystack.Contains(token, StringComparison.Ordinal));

        return Math.Clamp((int)Math.Round((double)matchedTokens / tokens.Count * 100), 0, 100);
    }

    private static string BuildCompanyDescription(IReadOnlyCollection<JobDto> jobs)
    {
        var firstJob = jobs.First();
        var locations = jobs
            .Select(job => job.Location)
            .Where(location => !string.IsNullOrWhiteSpace(location))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(3)
            .ToList();

        var locationText = locations.Count > 0
            ? $" Roles are currently open in {string.Join(", ", locations)}."
            : string.Empty;

        return $"{firstJob.CompanyName} has {jobs.Count} active job listing(s) in the current feed.{locationText}".Trim();
    }

    private static List<string> ExtractCommonSkills(IEnumerable<JobDto> jobs)
    {
        var ignoredWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "and", "with", "for", "the", "senior", "junior", "lead", "engineer", "developer",
            "manager", "remote", "hybrid", "role", "jobs", "job"
        };

        return jobs
            .SelectMany(job => $"{job.Title} {job.Description}".Split(new[] { ' ', ',', '.', '/', '(', ')', '-', ':' },
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Where(token => token.Length > 2 && !ignoredWords.Contains(token))
            .GroupBy(token => token, StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(group => group.Count())
            .ThenBy(group => group.Key)
            .Take(8)
            .Select(group => group.First())
            .ToList();
    }

    private static string InferCategory(string title, string description)
    {
        var combined = $"{title} {description}".ToLowerInvariant();

        if (combined.Contains("data") || combined.Contains("machine learning") || combined.Contains("ai"))
        {
            return "data";
        }

        if (combined.Contains("frontend") || combined.Contains("react") || combined.Contains("design"))
        {
            return "frontend";
        }

        if (combined.Contains("devops") || combined.Contains("cloud") || combined.Contains("kubernetes"))
        {
            return "devops";
        }

        return "software";
    }

    private static string StripHtml(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : value.Replace("<strong>", string.Empty, StringComparison.OrdinalIgnoreCase)
                .Replace("</strong>", string.Empty, StringComparison.OrdinalIgnoreCase)
                .Trim();

    private class AdzunaResponse
    {
        [JsonPropertyName("results")]
        public List<AdzunaResult>? Results { get; set; }
    }

    private class AdzunaResult
    {
        public string? Id { get; set; }
        public string? Title { get; set; }
        public AdzunaCompany? Company { get; set; }
        public AdzunaLocation? Location { get; set; }
        public string? Description { get; set; }

        [JsonPropertyName("redirect_url")]
        public string? RedirectUrl { get; set; }

        [JsonPropertyName("salary_min")]
        public double? SalaryMin { get; set; }

        [JsonPropertyName("salary_max")]
        public double? SalaryMax { get; set; }

        public string? Created { get; set; }
    }

    private class AdzunaCompany
    {
        [JsonPropertyName("display_name")]
        public string? DisplayName { get; set; }
    }

    private class AdzunaLocation
    {
        [JsonPropertyName("display_name")]
        public string? DisplayName { get; set; }
    }
}
