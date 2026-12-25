using System.Net;

namespace MasonLab.AdMob.Verification.Tests;

/// <summary>Answers every request with the current status and body, and counts requests.</summary>
internal sealed class StubHandler : HttpMessageHandler
{
    public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

    public string Body { get; set; } = string.Empty;

    public int Requests { get; private set; }

    public Uri? LastUri { get; private set; }

    public Exception? Throw { get; set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests++;
        LastUri = request.RequestUri;
        if (Throw is not null)
        {
            throw Throw;
        }

        return Task.FromResult(new HttpResponseMessage(Status) { Content = new StringContent(Body) });
    }
}
