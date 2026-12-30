using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace AnimalCompany.API
{
	internal class GZipContent : HttpContent
	{
		private readonly HttpContent _content;

		public GZipContent(HttpContent content)
		{
			_content = content;
			foreach (KeyValuePair<string, IEnumerable<string>> header in content.Headers)
			{
				Headers.TryAddWithoutValidation(header.Key, header.Value);
			}
			Headers.ContentEncoding.Add("gzip");
		}

		protected override async Task SerializeToStreamAsync(Stream stream, TransportContext context)
		{
			using (GZipStream gzipStream = new GZipStream(stream, CompressionMode.Compress, true))
			{
				await _content.CopyToAsync(gzipStream);
			}
		}

		protected override bool TryComputeLength(out long length)
		{
			length = -1L;
			return false;
		}
	}
}
