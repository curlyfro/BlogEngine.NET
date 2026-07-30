using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Net.Sockets;
using System.Collections.Generic;
using BlogEngine.Core.Data.Services;

namespace BlogEngine.Core.Web.Scripting
{
    /// <summary>
    /// The web resource filter.
    /// </summary>
    public class WebResourceFilter : Stream
    {
        #region Constants and Fields

        private readonly Stream sink;
        string HtmlOut;

        private static readonly Regex WebResourceRegex =
            new Regex(
                "<script\\s*src=\"((?=[^\"]*webresource.axd)[^\"]*)\"\\s*type=\"text/javascript\"[^>]*>[^<]*(?:</script>)?",
                RegexOptions.IgnoreCase | RegexOptions.Compiled);

        #endregion

        #region Constructors and Destructors

        public WebResourceFilter(Stream sink)
        {
            this.sink = sink;
            HtmlOut = "";
        }

        #endregion

        #region Properties

        public override bool CanRead => true;
        public override bool CanSeek => true;
        public override bool CanWrite => true;
        public override long Length => 0;
        public override long Position { get; set; }

        #endregion

        #region Public Methods

        public override void Close()
        {
            if (HtmlOut.Contains("webresource.axd", StringComparison.OrdinalIgnoreCase) && BlogSettings.Instance.CompressWebResource)
            {
                Regex reg = new Regex("<script\\s*src=\"((?=[^\"]*webresource.axd)[^\"]*)\"\\s*type=\"text/javascript\"[^>]*>[^<]*(?:</script>)?", RegexOptions.IgnoreCase);
                bool found = false;
                int idx = 0;
                var resKey = "";
                var resources = new List<string>();

                foreach (Match m in reg.Matches(HtmlOut))
                {
                    if (!found)
                        idx = HtmlOut.IndexOf(m.Value);

                    var resUrl = GetScriptPathFromJsTag(m.Value);
                    resKey += resUrl;
                    resources.Add(resUrl);
                    HtmlOut = HtmlOut.Replace(m.Value, "");
                    found = true;
                }

                if (found)
                {
                    var hashKey = resKey.GetHashCode().ToString();
                    if (Blog.CurrentInstance.Cache[hashKey] == null)
                    {
                        var resValue = "";
                        foreach (var r in resources)
                        {
                            resValue += RetrieveRemoteFile(r);
                        }
                        Blog.CurrentInstance.Cache.Insert(hashKey, resValue);
                    }

                    if (HtmlOut.Contains("</head>", StringComparison.OrdinalIgnoreCase))
                    {
                        HtmlOut = HtmlOut.Insert(idx,
                            $"\n<script src=\"{Utils.RelativeWebRoot}res-{resKey.GetHashCode()}.js.axd\" type=\"text/javascript\"></script>");
                    }
                }
            }

            // parse custom fields
            HtmlOut = CustomFieldsParser.GetPageHtml(HtmlOut);

            var outdata = Encoding.UTF8.GetBytes(HtmlOut);

            sink.Write(outdata, 0, outdata.GetLength(0));
            sink.Close();
        }

        public string Evaluator(Match match)
        {
            var relative = match.Groups[1].Value;
            var absolute = HttpContext.Current.Request.Url.GetLeftPart(UriPartial.Authority);
            return match.Value.Replace(
                relative, $"{Utils.ApplicationRelativeWebRoot}js.axd?path={HttpUtility.UrlEncode(absolute + relative)}");
        }

        public override void Flush()
        {
            this.sink.Flush();
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            return this.sink.Read(buffer, offset, count);
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            return this.sink.Seek(offset, origin);
        }

        public override void SetLength(long value)
        {
            this.sink.SetLength(value);
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            var html = Encoding.UTF8.GetString(buffer, offset, count);
            HtmlOut += html;
        }

        static internal string GetScriptPathFromJsTag(string tag)
        {
            int start = tag.IndexOf("src=") + 5;
            int end = tag.IndexOf("\"", start);

            if (tag.Contains("js.axd?path="))
            {
                start = tag.IndexOf("path=") + 5;
            }
            else
            {
                if (tag.Contains(".js", StringComparison.OrdinalIgnoreCase))
                    end = tag.IndexOf(".js") + 3;
                else
                    end = tag.IndexOf("\"", start);
            }
            if (end < start || (end - start < 0))
                return string.Empty;

            return tag.Substring(start, end - start);
        }

        private static string RetrieveRemoteFile(string file)
        {
            file = Utils.AbsoluteWebRoot.ToString() + file.Substring(1); 
            Uri url;
            if (Uri.TryCreate(file, UriKind.Absolute, out url))
            {
                try
                {
                    var script = new RemoteFile(url, false).GetFileAsString();
                    
                    if (BlogSettings.Instance.CompressWebResource)
                    {
                        var min = new JavascriptMinifier();
                        return min.Minify(script);
                    }
                    
                    return script;
                }
                catch (SocketException)
                {
                }
            }
            return string.Empty;
        }

        #endregion
    }
}
