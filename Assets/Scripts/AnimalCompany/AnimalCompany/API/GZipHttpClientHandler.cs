using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace AnimalCompany.API
{
	internal class GZipHttpClientHandler : DelegatingHandler
	{
		public GZipHttpClientHandler(HttpMessageHandler innerHandler)
		{
			InnerHandler = innerHandler;
		}

		protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
		{
			if ((request.Method == HttpMethod.Post || request.Method == HttpMethod.Put) && request.Content != null)
			{
				request.Content = new GZipContent(request.Content);
			}
			return base.SendAsync(request, ct);
		}
	}
}
