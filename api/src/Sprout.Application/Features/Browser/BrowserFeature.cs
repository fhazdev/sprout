using Microsoft.Extensions.DependencyInjection;
using Sprout.Application.Features.Browser.RecordBrowserError;
using Sprout.Application.Features.Browser.RecordPageLoad;

namespace Sprout.Application.Features.Browser;

/// <summary>What the web app says about how it runs in people's browsers. The log lines are the only record.</summary>
internal static class BrowserFeature
{
    public static IServiceCollection AddBrowserFeature(this IServiceCollection services) =>
        services
            .AddCommandHandler<RecordPageLoadCommand, RecordPageLoadHandler>()
            .AddValidator<RecordPageLoadCommand, RecordPageLoadValidator>()
            .AddCommandHandler<RecordBrowserErrorCommand, RecordBrowserErrorHandler>()
            .AddValidator<RecordBrowserErrorCommand, RecordBrowserErrorValidator>();
}
