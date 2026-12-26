using System.Collections.Generic;
using System.Linq;

namespace Nullref.Geolocation.ApiGateway.ApiClient
{
    public abstract class ClientBase : IDisposable
    {
        private bool disposedValue;

        public System.Net.Http.Headers.AuthenticationHeaderValue? TemplateAuthorization { get; set; } = null;
        public List<Tuple<string, string>> TemplateRequestHeaders { get; } = new List<Tuple<string, string>>();

        protected virtual void Dispose(bool disposing)
        {
            if (!disposedValue)
            {
                disposedValue = true;
            }
        }

        void IDisposable.Dispose()
        {
            Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }
    }

    public partial class LocationClient
    {
        partial void PrepareRequest(System.Net.Http.HttpClient client, System.Net.Http.HttpRequestMessage request, string url)
        {
            // Remove any null-keyed headers that can cause issues
            var tempList = client.DefaultRequestHeaders.Where(x => x.Key != null).ToList();
            if (tempList.Count != client.DefaultRequestHeaders.Count())
            {
                client.DefaultRequestHeaders.Clear();
                foreach (var item in tempList)
                    client.DefaultRequestHeaders.Add(item.Key, item.Value);
            }

            if (TemplateAuthorization != null)
                request.Headers.Authorization = TemplateAuthorization;
            TemplateRequestHeaders.ForEach(x => request.Headers.Add(x.Item1, x.Item2));
        }
    }
}
