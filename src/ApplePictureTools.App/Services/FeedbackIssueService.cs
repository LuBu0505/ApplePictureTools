using System.Text;
using Windows.System;

namespace ApplePictureTools.App.Services;

public static class FeedbackIssueService
{
    private const string IssuesNewUrl = "https://github.com/LuBu0505/ApplePictureTools/issues/new";

    public static Task OpenIssueAsync(string title, string body)
    {
        var uri = BuildIssueUri(title, body);
        return Launcher.LaunchUriAsync(uri).AsTask();
    }

    public static Uri BuildIssueUri(string title, string body)
    {
        var query = new StringBuilder();
        query.Append("?title=").Append(Uri.EscapeDataString(string.IsNullOrWhiteSpace(title) ? "Apple Picture Tools Feedback" : title));
        query.Append("&body=").Append(Uri.EscapeDataString(body));
        query.Append("&labels=").Append(Uri.EscapeDataString("feedback"));
        return new Uri(IssuesNewUrl + query);
    }

    public static string BuildCrashIssueBody(Exception exception)
        => $"""
        ## 崩溃反馈

        请在这里补充你当时正在执行的操作：

        ## 错误信息

        ```text
        {exception.GetType().FullName}: {exception.Message}
        {exception.StackTrace}
        ```

        ## 环境

        - App: Apple Picture Tools
        - OS: Windows
        - Time: {DateTimeOffset.Now:O}
        """;
}