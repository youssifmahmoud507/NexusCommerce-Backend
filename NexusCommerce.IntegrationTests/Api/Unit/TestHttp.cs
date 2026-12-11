using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;

namespace NexusCommerce.IntegrationTests.Api.Unit;

internal static class TestHttp
{
    public static (DefaultHttpContext Context, CallbackResponseFeature Response) NewContext(string path = "/api/v1/things")
    {
        var response = new CallbackResponseFeature();
        var features = new FeatureCollection();
        features.Set<IHttpRequestFeature>(new HttpRequestFeature());
        features.Set<IHttpResponseFeature>(response);

        var context = new DefaultHttpContext(features);
        context.Request.Path = path;
        return (context, response);
    }
}
