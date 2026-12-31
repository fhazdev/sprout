namespace Sprout.Application.Features.Browser.RecordBrowserError;

/// <param name="Type">The JavaScript type of the error, such as "TypeError".</param>
/// <param name="Place">Where it happened in the web app's own files, such as "index-B1x2.js:12:345".</param>
public sealed record RecordBrowserErrorCommand(string Type, string Place) : ICommand;
