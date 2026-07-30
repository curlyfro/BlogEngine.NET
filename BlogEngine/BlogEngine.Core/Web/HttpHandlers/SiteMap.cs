namespace BlogEngine.Core.Web.HttpHandlers
{
    using System;
    using System.Globalization;
    using System.Linq;
    using System.Web;
    using System.Xml;

    /// <summary>
    /// A blog sitemap suitable for Google Sitemap as well as
    ///     other big search engines such as MSN/Live, Yahoo and Ask.
    /// </summary>
    public class SiteMap : IHttpHandler
    {
        #region Properties

        public bool IsReusable
        {
            get { return false; }
        }

        #endregion

        #region Implemented Interfaces

        #region IHttpHandler

        public void ProcessRequest(HttpContext context)
        {
            using (var writer = XmlWriter.Create(context.Response.OutputStream))
            {
                writer.WriteStartElement("urlset", BlogConfig.SiteMapUrlSet);

                // Posts
                foreach (var post in Post.Posts.Where(post => post.IsVisibleToPublic))
                {
                    writer.WriteStartElement("url");
                    writer.WriteElementString("loc", post.AbsoluteLink.AbsoluteUri.ToString());
                    writer.WriteElementString(
                        "lastmod", post.DateModified.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                    writer.WriteElementString("changefreq", "monthly");
                    writer.WriteEndElement();
                }

                // Pages
                foreach (var page in Page.Pages.Where(page => page.IsVisibleToPublic))
                {
                    writer.WriteStartElement("url");
                    writer.WriteElementString("loc", page.AbsoluteLink.AbsoluteUri);
                    writer.WriteElementString(
                        "lastmod", page.DateModified.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                    writer.WriteElementString("changefreq", "monthly");
                    writer.WriteEndElement();
                }

                // Contact
                writer.WriteStartElement("url");
                writer.WriteElementString("loc", $"{Utils.AbsoluteWebRoot}contact.aspx");
                writer.WriteElementString("lastmod", DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                writer.WriteElementString("changefreq", "monthly");
                writer.WriteEndElement();

                // Blog
                if (Page.GetFrontPage() != null)
                {
                    writer.WriteStartElement("url");
                    writer.WriteElementString("loc", $"{Utils.AbsoluteWebRoot}blog.aspx");
                    writer.WriteElementString(
                        "lastmod", DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                    writer.WriteElementString("changefreq", "daily");
                    writer.WriteEndElement();
                }

                writer.WriteEndElement();
            }

            context.Response.ContentType = "text/xml";
        }

        #endregion

        #endregion
    }
}
