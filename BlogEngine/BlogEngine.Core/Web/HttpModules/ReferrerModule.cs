namespace BlogEngine.Core.Web.HttpModules
{
    using System;
    using System.Collections;
    using System.Net;
    using System.Threading;
    using System.Web;

    /// <summary>
    /// Referrer Module
    /// </summary>
    public class ReferrerModule : IHttpModule
    {
        #region Events

        /// <summary>
        ///     Occurs when a visitor enters the website and the referrer is logged.
        /// </summary>
        public static event EventHandler<EventArgs> ReferrerRegistered;

        #endregion

        #region Implemented Interfaces

        #region IHttpModule

        public void Dispose()
        {
        }

        public void Init(HttpApplication context)
        {
            context.EndRequest += ContextBeginRequest;
        }

        #endregion

        #endregion

        #region Methods

        private static void BeginRegisterClick(DictionaryEntry entry)
        {
            try
            {
                var referrer = (Uri)entry.Key;
                var url = (Uri)entry.Value;

                RegisterClick(url, referrer);
                OnReferrerRegistered(referrer);
            }
            catch (Exception)
            {
            }
        }

        private static bool IsSearchEngine(string referrer)
        {
            var lower = referrer.ToUpperInvariant();
            return (lower.Contains("YAHOO") && lower.Contains("P=")) || (lower.Contains("?Q=") || lower.Contains("&Q="));
        }

        private static bool IsSpam(Uri referrer, Uri url)
        {
            try
            {
                using (var client = new WebClient())
                {
                    var html = client.DownloadString(referrer).ToUpperInvariant();
                    var subdomain = Utils.GetSubDomain(url);
                    var host = url.Host.ToUpperInvariant();

                    if (subdomain != null)
                    {
                        host = host.Replace($"{subdomain.ToUpperInvariant()}.", string.Empty);
                    }

                    return !html.Contains(host);
                }
            }
            catch
            {
                return true;
            }
        }

        private static void OnReferrerRegistered(Uri referrer)
        {
            if (ReferrerRegistered != null)
            {
                ReferrerRegistered(referrer, EventArgs.Empty);
            }
        }

        private static void RegisterClick(Uri url, Uri referrer)
        {
            Referrer refer = null;
            if (Referrer.Referrers != null && Referrer.Referrers.Count > 0)
            {
                refer =
                    Referrer.Referrers.Find(
                        r => r.ReferrerUrl.Equals(referrer) && r.Url.Equals(url) && r.Day == DateTime.Today);
            }

            if (refer == null)
            {
                refer = new Referrer
                    {
                        Day = DateTime.Today,
                        ReferrerUrl = referrer,
                        Url = url,
                        PossibleSpam = IsSpam(referrer, url)
                    };
            }

            refer.Count += 1;
            refer.Save();
        }

        private static void ContextBeginRequest(object sender, EventArgs e)
        {
            var context = ((HttpApplication)sender).Context;
            if (!BlogSettings.Instance.EnableReferrerTracking) { return; }

            if (!context.Request.Path.ToUpperInvariant().Contains(".ASPX"))
            {
                return;
            }

            if (context.Request.UrlReferrer == null)
            {
                return;
            }

            var referrer = context.Request.UrlReferrer;
            if (!referrer.Host.Equals(Utils.AbsoluteWebRoot.Host, StringComparison.OrdinalIgnoreCase) &&
                !IsSearchEngine(referrer.ToString()))
            {
                Guid blogId = Blog.CurrentInstance.Id;

                ThreadPool.QueueUserWorkItem(state =>
                    {
                        Blog.InstanceIdOverride = blogId;
                        BeginRegisterClick(new DictionaryEntry(referrer, context.Request.Url));
                    });
            }
        }

        #endregion
    }
}
