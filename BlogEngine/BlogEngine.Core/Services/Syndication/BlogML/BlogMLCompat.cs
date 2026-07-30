using System;
using System.Collections.Generic;
using System.Xml;

namespace BlogML
{
    /// <summary>
    /// Minimal BlogML serializer for deserialization of BlogML XML format.
    /// Replaces the legacy BlogML.dll dependency.
    /// </summary>
    public static class BlogMLSerializer
    {
        /// <summary>
        /// Deserializes a BlogML XML document into a BlogMLBlog object.
        /// </summary>
        public static BlogML.Xml.BlogMLBlog Deserialize(XmlReader reader)
        {
            var blog = new BlogML.Xml.BlogMLBlog();

            var doc = new XmlDocument();
            doc.Load(reader);

            // Try to load categories
            var categoryNodes = doc.GetElementsByTagName("category");
            foreach (XmlNode catNode in categoryNodes)
            {
                if (catNode.ParentNode?.LocalName == "categories")
                {
                    var cat = new BlogML.Xml.BlogMLCategory();
                    if (catNode.Attributes != null)
                    {
                        cat.ID = catNode.Attributes["id"]?.Value ?? "";
                        cat.ParentRef = catNode.Attributes["parentref"]?.Value ?? "";
                        var dateCreated = catNode.Attributes["date-created"]?.Value;
                        if (!string.IsNullOrEmpty(dateCreated) && DateTime.TryParse(dateCreated, out var dc))
                            cat.DateCreated = dc;
                        var dateModified = catNode.Attributes["date-modified"]?.Value;
                        if (!string.IsNullOrEmpty(dateModified) && DateTime.TryParse(dateModified, out var dm))
                            cat.DateModified = dm;
                    }
                    // Get title from child element
                    foreach (XmlNode child in catNode.ChildNodes)
                    {
                        if (child.LocalName == "title")
                            cat.Title = child.InnerText;
                        if (child.LocalName == "description")
                            cat.Description = child.InnerText;
                    }
                    // Fallback to attribute
                    if (string.IsNullOrEmpty(cat.Title) && catNode.Attributes?["title"] != null)
                        cat.Title = catNode.Attributes["title"].Value;

                    blog.Categories.Add(cat);
                }
            }

            // Load posts
            var postNodes = doc.GetElementsByTagName("post");
            foreach (XmlNode postNode in postNodes)
            {
                var post = new BlogML.Xml.BlogMLPost();
                if (postNode.Attributes != null)
                {
                    post.ID = postNode.Attributes["id"]?.Value ?? "";
                    post.PostUrl = postNode.Attributes["post-url"]?.Value ?? "";
                    var postType = postNode.Attributes["type"]?.Value ?? "normal";
                    post.PostType = postType.Equals("normal", StringComparison.OrdinalIgnoreCase)
                        ? BlogML.Xml.BlogPostTypes.Normal
                        : BlogML.Xml.BlogPostTypes.Article;
                    var approved = postNode.Attributes["approved"]?.Value;
                    post.Approved = approved == null || approved.Equals("true", StringComparison.OrdinalIgnoreCase);
                    var dateCreated = postNode.Attributes["date-created"]?.Value;
                    if (!string.IsNullOrEmpty(dateCreated) && DateTime.TryParse(dateCreated, out var dc))
                        post.DateCreated = dc;
                    var dateModified = postNode.Attributes["date-modified"]?.Value;
                    if (!string.IsNullOrEmpty(dateModified) && DateTime.TryParse(dateModified, out var dm))
                        post.DateModified = dm;
                }
                foreach (XmlNode child in postNode.ChildNodes)
                {
                    if (child.LocalName == "title")
                        post.Title = child.InnerText;
                    if (child.LocalName == "content")
                        post.Content = new BlogML.Xml.BlogMLContent { UncodedText = child.InnerText };
                    if (child.LocalName == "excerpt")
                        post.Excerpt = new BlogML.Xml.BlogMLContent { UncodedText = child.InnerText };
                    if (child.LocalName == "authors")
                    {
                        foreach (XmlNode authorRef in child.ChildNodes)
                        {
                            if (authorRef.Attributes?["ref"] != null)
                            {
                                post.Authors.Add(new BlogML.Xml.BlogMLAuthorReference
                                {
                                    Ref = authorRef.Attributes["ref"].Value
                                });
                            }
                        }
                    }
                    if (child.LocalName == "categories")
                    {
                        foreach (XmlNode catRef in child.ChildNodes)
                        {
                            if (catRef.Attributes?["ref"] != null)
                            {
                                post.Categories.Add(new BlogML.Xml.BlogMLCategoryReference
                                {
                                    Ref = catRef.Attributes["ref"].Value
                                });
                            }
                        }
                    }
                }
                blog.Posts.Add(post);
            }

            return blog;
        }
    }
}

namespace BlogML.Xml
{
    /// <summary>
    /// Represents a BlogML blog document.
    /// </summary>
    public class BlogMLBlog
    {
        public List<BlogMLCategory> Categories { get; set; } = new List<BlogMLCategory>();
        public List<BlogMLPost> Posts { get; set; } = new List<BlogMLPost>();
        public string Title { get; set; }
        public string SubTitle { get; set; }
        public DateTime DateCreated { get; set; }
    }

    /// <summary>
    /// Represents a BlogML category.
    /// </summary>
    public class BlogMLCategory
    {
        public string ID { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public DateTime DateCreated { get; set; }
        public DateTime DateModified { get; set; }
        public string ParentRef { get; set; }
    }

    /// <summary>
    /// Represents a BlogML post.
    /// </summary>
    public class BlogMLPost
    {
        public string ID { get; set; }
        public string Title { get; set; }
        public string PostUrl { get; set; }
        public BlogPostTypes PostType { get; set; }
        public DateTime DateCreated { get; set; }
        public DateTime DateModified { get; set; }
        public bool Approved { get; set; } = true;
        public BlogMLContent Content { get; set; } = new BlogMLContent();
        public BlogMLContent Excerpt { get; set; } = new BlogMLContent();
        public List<BlogMLCategoryReference> Categories { get; set; } = new List<BlogMLCategoryReference>();
        public List<BlogMLAuthorReference> Authors { get; set; } = new List<BlogMLAuthorReference>();
    }

    /// <summary>
    /// Represents text content in BlogML format.
    /// </summary>
    public class BlogMLContent
    {
        public string UncodedText { get; set; } = string.Empty;
    }

    /// <summary>
    /// Represents a reference to a category within a post.
    /// </summary>
    public class BlogMLCategoryReference
    {
        public string Ref { get; set; }
    }

    /// <summary>
    /// Represents a reference to an author within a post.
    /// </summary>
    public class BlogMLAuthorReference
    {
        public string Ref { get; set; }
    }

    /// <summary>
    /// Types of blog posts.
    /// </summary>
    public enum BlogPostTypes
    {
        Normal,
        Article
    }
}
