namespace BlogEngine.Core.Web.HttpHandlers
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Text;
    using System.Web;
    using System.Xml;

    /// <summary>
    /// Based on John Dyer's (http://johndyer.name/) extension.
    /// </summary>
    public class Foaf : IHttpHandler
    {
        #region Constants and Fields

        private static Dictionary<string, string> xmlNamespaces;

        #endregion

        #region Properties

        public bool IsReusable
        {
            get { return false; }
        }

        private static Dictionary<string, string> SupportedNamespaces
        {
            get
            {
                return xmlNamespaces ??
                       (xmlNamespaces =
                        new Dictionary<string, string>
                            {
                                { "foaf", "http://xmlns.com/foaf/0.1/" },
                                { "admin", "http://webns.net/mvcb/" },
                                { "rdfs", "http://www.w3.org/2000/01/rdf-schema#" }
                            });
            }
        }

        #endregion

        #region Implemented Interfaces

        #region IHttpHandler

        public void ProcessRequest(HttpContext context)
        {
            var filename = context.Request.Url.ToString();
            var name =
                filename.Substring(filename.LastIndexOf("/") + 1).Replace(".axd", string.Empty).Replace(
                    "foaf_", string.Empty).Replace("foaf", string.Empty);

            // [PORT-TODO: Membership.GetAllUsers() does not exist in ASP.NET Core. Fallback to using BlogSettings author name or current user.]
            if (name == string.Empty)
            {
                name = BlogSettings.Instance.AuthorName ?? Security.CurrentUser.Identity.Name;
            }

            context.Response.ContentType = "application/rdf+xml";
            this.WriteFoaf(context, name);
        }

        #endregion

        #endregion

        #region Methods

        private static string CalculateSha1(string text, Encoding enc)
        {
            var buffer = enc.GetBytes(text);
            var cryptoTransformSha1 = new SHA1CryptoServiceProvider();
            var hash = BitConverter.ToString(cryptoTransformSha1.ComputeHash(buffer)).Replace("-", string.Empty);
            return hash.ToLower();
        }

        private static void CloseWriter(XmlWriter xmlWriter)
        {
            xmlWriter.WriteEndElement();
            xmlWriter.WriteEndDocument();
            xmlWriter.Close();
        }

        private static XmlWriter GetWriter(Stream stream)
        {
            var settings = new XmlWriterSettings { Encoding = Encoding.UTF8, Indent = true };
            var xmlWriter = XmlWriter.Create(stream, settings);

            xmlWriter.WriteStartDocument();
            xmlWriter.WriteStartElement("rdf", "RDF", "http://www.w3.org/1999/02/22-rdf-syntax-ns#");

            foreach (var prefix in SupportedNamespaces.Keys)
            {
                xmlWriter.WriteAttributeString("xmlns", prefix, null, SupportedNamespaces[prefix]);
            }

            return xmlWriter;
        }

        private void WriteFoaf(HttpContext context, string name)
        {
            var writer = GetWriter(context.Response.OutputStream);

            writer.WriteStartElement("foaf", "PersonalProfileDocument", null);
            writer.WriteAttributeString("rdf", "about", null, string.Empty);
            writer.WriteStartElement("foaf", "maker", null);
            writer.WriteAttributeString("rdf", "resource", null, "#me");
            writer.WriteEndElement();
            writer.WriteStartElement("foaf", "primaryTopic", null);
            writer.WriteAttributeString("rdf", "resource", null, "#me");
            writer.WriteEndElement();
            writer.WriteEndElement();

            var ap = AuthorProfile.GetProfile(name);

            if (ap != null && !ap.Private)
            {
                var me = new FoafPerson("#me", ap) { Friends = new List<FoafPerson>() };

                // [PORT-TODO: Membership.GetAllUsers() not available. Skipping friend enumeration from membership. Only blog roll friends are added.]

                // assume blog roll = friends
                var blogroll = new Data.ViewModels.BlogRollVM();
                foreach (var br in blogroll.BlogRolls)
                {
                    var title = br.Title;
                    var url = br.BlogUrl.ToString();

                    var foaf = new FoafPerson(title) { Name = title, Blog = url };

                    if (Blog.CurrentInstance.Cache[$"foaf:{title}"] == null)
                    {
                        var docs = Utils.FindSemanticDocuments(new Uri(url), "foaf");
                        if (docs.Count > 0)
                        {
                            foreach (var key in docs.Keys)
                            {
                                Blog.CurrentInstance.Cache.Insert($"foaf:{title}", key.ToString());
                                break;
                            }
                        }
                        else
                        {
                            Blog.CurrentInstance.Cache.Insert($"foaf:{title}", "0");
                        }
                    }

                    var seeAlso = (string)Blog.CurrentInstance.Cache[$"foaf:{title}"];
                    if (seeAlso != null && seeAlso.Contains("://"))
                    {
                        foaf.Rdf = seeAlso;
                    }

                    me.Friends.Add(foaf);
                }

                this.WriteFoafPerson(writer, me);
            }

            CloseWriter(writer);
        }

        private void WriteFoafPerson(XmlWriter writer, FoafPerson person)
        {
            writer.WriteStartElement("foaf", "Person", null);

            writer.WriteElementString("foaf", "name", null, person.Name);
            if (person.Title != string.Empty)
                writer.WriteElementString("foaf", "title", null, person.Title);
            if (person.Firstname != string.Empty)
                writer.WriteElementString("foaf", "givenname", null, person.Firstname);
            if (person.Lastname != string.Empty)
                writer.WriteElementString("foaf", "family_name", null, person.Lastname);
            if (!string.IsNullOrEmpty(person.Email))
                writer.WriteElementString("foaf", "mbox_sha1sum", null, CalculateSha1(person.Email, Encoding.UTF8));

            if (!string.IsNullOrEmpty(person.Homepage))
            {
                writer.WriteStartElement("foaf", "homepage", null);
                writer.WriteAttributeString("rdf", "resource", null, person.Homepage);
                writer.WriteEndElement();
            }

            if (!string.IsNullOrEmpty(person.Blog))
            {
                writer.WriteStartElement("foaf", "weblog", null);
                writer.WriteAttributeString("rdf", "resource", null, person.Blog);
                writer.WriteEndElement();
            }

            if (person.Rdf != string.Empty && person.Rdf != HttpContext.Current.Request.Url.ToString())
            {
                writer.WriteStartElement("rdfs", "seeAlso", null);
                writer.WriteAttributeString("rdf", "resource", null, person.Rdf);
                writer.WriteEndElement();
            }

            if (!string.IsNullOrEmpty(person.Birthday))
                writer.WriteElementString("foaf", "birthday", null, person.Birthday);

            if (!string.IsNullOrEmpty(person.PhotoUrl))
            {
                writer.WriteStartElement("foaf", "depiction", null);
                writer.WriteAttributeString("rdf", "resource", null, person.PhotoUrl);
                writer.WriteEndElement();
            }

            if (!string.IsNullOrEmpty(person.Phone))
                writer.WriteElementString("foaf", "phone", null, person.Phone);

            if (person.Friends != null && person.Friends.Count > 0)
            {
                foreach (var friend in person.Friends)
                {
                    writer.WriteStartElement("foaf", "knows", null);
                    this.WriteFoafPerson(writer, friend);
                    writer.WriteEndElement();
                }
            }

            writer.WriteEndElement();
        }

        #endregion
    }

    /// <summary>
    /// Temporary class for transmitting FOAF attributes
    /// </summary>
    public class FoafPerson
    {
        public FoafPerson(string id)
        {
            this.Birthday = string.Empty;
            this.Blog = string.Empty;
            this.Email = string.Empty;
            this.Firstname = string.Empty;
            this.Homepage = string.Empty;
            this.Image = string.Empty;
            this.Lastname = string.Empty;
            this.Name = string.Empty;
            this.Phone = string.Empty;
            this.PhotoUrl = string.Empty;
            this.Rdf = string.Empty;
            this.Title = string.Empty;
            this.Id = id;
        }

        public FoafPerson(string id, AuthorProfile ap)
        {
            this.Homepage = string.Empty;
            this.Title = string.Empty;
            this.Id = string.IsNullOrEmpty(id) ? "#me" : id;
            this.Name = ap.FullName;
            this.Email = ap.EmailAddress;
            this.Blog = Utils.AbsoluteWebRoot.ToString();
            this.Rdf = $"{Utils.AbsoluteWebRoot}foaf_{ap.UserName}.axd";
            this.Firstname = ap.FirstName;
            this.Lastname = ap.LastName;
            this.Image = ap.PhotoUrl;
            this.Birthday = ap.Birthday.ToString("yyyy-MM-dd");
            this.Phone = ap.PhoneMain;
            this.PhotoUrl = ap.PhotoUrl;
        }

        public string Birthday { get; set; }
        public string Blog { get; set; }
        public string Email { get; set; }
        public string Firstname { get; set; }
        public List<FoafPerson> Friends { get; set; }
        public string Homepage { get; set; }
        public string Id { get; set; }
        public string Image { get; set; }
        public string Lastname { get; set; }
        public string Name { get; set; }
        public string Phone { get; set; }
        public string PhotoUrl { get; set; }
        public string Rdf { get; set; }
        public string Title { get; set; }
    }
}
