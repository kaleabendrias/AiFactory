using Microsoft.Extensions.Options;

namespace AiFactory.Infra.Ai.Options;

public sealed class OllamaOptionsValidator : IValidateOptions<OllamaOptions>
{
    public ValidateOptionsResult Validate(string? name, OllamaOptions options)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(options.BaseUrl) ||
            !Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out _))
        {
            errors.Add($"{nameof(options.BaseUrl)} must be a valid absolute URL.");
        }

        if (options.TimeoutSeconds is < 5 or > 1800)
            errors.Add($"{nameof(options.TimeoutSeconds)} must be between 5 and 1800.");

        if (string.IsNullOrWhiteSpace(options.ProductManagerModel))
            errors.Add($"{nameof(options.ProductManagerModel)} is required.");

        if (string.IsNullOrWhiteSpace(options.CoderModel))
            errors.Add($"{nameof(options.CoderModel)} is required.");

        if (options.Temperature is < 0 or > 2)
            errors.Add($"{nameof(options.Temperature)} must be between 0 and 2.");

        return errors.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(errors);
    }
}

public sealed class CodeOutputOptionsValidator : IValidateOptions<CodeOutputOptions>
{
    public ValidateOptionsResult Validate(string? name, CodeOutputOptions options)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(options.RootPath))
            errors.Add($"{nameof(options.RootPath)} is required.");

        if (options.MaxFilesPerGeneration <= 0)
            errors.Add($"{nameof(options.MaxFilesPerGeneration)} must be > 0.");

        if (options.MaxFileSizeBytes <= 0)
            errors.Add($"{nameof(options.MaxFileSizeBytes)} must be > 0.");

        if (options.AllowedExtensions.Count == 0)
            errors.Add($"{nameof(options.AllowedExtensions)} must contain at least one extension.");

        foreach (var ext in options.AllowedExtensions)
        {
            if (!ext.StartsWith('.'))
            {
                errors.Add($"Extension '{ext}' must start with '.'.");
            }
        }

        return errors.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(errors);
    }
}
