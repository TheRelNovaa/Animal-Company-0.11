using ILogger = Nakama.ILogger;
using Nakama.TinyJson;
using System.Net.Http.Headers;
using System.Net;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Nakama;

namespace AnimalCompany.API
{
	public class HttpRequestAdapter : IHttpAdapter
	{
		private readonly HttpClient _httpClient;

		public ILogger Logger { get; set; }

		public TransientExceptionDelegate TransientExceptionDelegate => IsTransientException;

		public string ClientAgentHeader { get; set; }

		public HttpRequestAdapter(HttpClient httpClient)
		{
			_httpClient = httpClient;
			_httpClient.Timeout = Timeout.InfiniteTimeSpan;
		}

		public async Task<string> SendAsync(string method, Uri uri, IDictionary<string, string> headers, byte[] body, int timeout, CancellationToken? userCancelToken)
		{
			HttpRequestMessage request = new HttpRequestMessage();
			request.RequestUri = uri;
			request.Method = new HttpMethod(method);
			request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
			foreach (KeyValuePair<string, string> header in headers)
			{
				request.Headers.Add(header.Key, header.Value);
			}
			if (!string.IsNullOrEmpty(ClientAgentHeader))
			{
				request.Headers.Add("X-AC-User-Agent", ClientAgentHeader);
			}
			if (body != null)
			{
				request.Content = new ByteArrayContent(body);
			}
			CancellationTokenSource timeoutSource = new CancellationTokenSource();
			CancellationToken cancelToken = timeoutSource.Token;
			timeoutSource.CancelAfter(TimeSpan.FromSeconds(timeout));
			CancellationTokenSource linkedSource = userCancelToken.HasValue ? CancellationTokenSource.CreateLinkedTokenSource(cancelToken, userCancelToken.Value) : null;
			Logger?.InfoFormat("Send: method='{0}', uri='{1}', body='{2}'", method, uri, body);
			HttpResponseMessage response = await _httpClient.SendAsync(request, linkedSource?.Token ?? cancelToken);
			string contents = await response.Content.ReadAsStringAsync();
			response.Content?.Dispose();
			if ((int)response.StatusCode >= 500)
			{
				throw new ApiResponseException((int)response.StatusCode, contents, -1);
			}
			Logger?.InfoFormat("Received: status={0}, contents='{1}'", response.StatusCode, contents);
			if (response.IsSuccessStatusCode)
			{
				return contents;
			}
			Dictionary<string, object> decoded = contents.FromJson<Dictionary<string, object>>();
			string message = decoded.ContainsKey("message") ? decoded["message"].ToString() : string.Empty;
			int grpcCode = decoded.ContainsKey("code") ? (int)decoded["code"] : -1;
			ApiResponseException exception = new ApiResponseException((int)response.StatusCode, message, grpcCode);
			if (decoded.ContainsKey("error"))
			{
				IHttpAdapterUtil.CopyResponseError(this, decoded["error"], exception);
			}
			throw exception;
		}

		public static HttpRequestAdapter WithGzip(bool decompression = false, bool compression = false)
		{
			HttpClientHandler handler = new HttpClientHandler();
			if (handler.SupportsAutomaticDecompression && decompression)
			{
				handler.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
			}
			HttpMessageHandler messageHandler = handler;
			if (compression)
			{
				messageHandler = new GZipHttpClientHandler(handler);
			}
			return new HttpRequestAdapter(new HttpClient(messageHandler));
		}

		private bool IsTransientException(Exception e)
		{
			return e is ApiResponseException apiException && (apiException.StatusCode == 500 || apiException.StatusCode == 502 || apiException.StatusCode == 503 || apiException.StatusCode == 504);
		}
	}
}
