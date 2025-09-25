namespace BlogEngine.Core.Web.Controls
{
using System.IO;
using System.Web;

    /// <summary>
    /// The RewriteFormHtmlTextWriter class implements Form action tag rewriting for rewritten pages
    ///     on Mono.
    /// </summary>
    public class RewriteFormHtmlTextWriter : TextWriter
    {
        private readonly TextWriter _innerWriter;
        #region Constructors and Destructors

        /// <summary>
        /// Initializes a new instance of the <see cref="RewriteFormHtmlTextWriter"/> class.
        /// </summary>
        /// <param name="writer">
        /// The writer.
        /// </param>
        public RewriteFormHtmlTextWriter(TextWriter writer)
        {
            _innerWriter = writer;
        }

        /// <summary>
        /// Gets the encoding of the output stream.
        /// </summary>
        public override System.Text.Encoding Encoding => _innerWriter.Encoding;

        #endregion

        #region Public Methods

        /// <summary>
        /// Writes the specified markup attribute and value to the output stream, and, if specified, writes the value encoded.
        /// </summary>
        /// <param name="name">
        /// The markup attribute to write to the output stream.
        /// </param>
        /// <param name="value">
        /// The value assigned to the attribute.
        /// </param>
        /// <param name="encode">
        /// true to encode the attribute and its assigned value; otherwise, false.
        /// </param>
        public void WriteAttribute(string name, string value, bool encode)
        {
            // Mono has issues identifying relative paths when the url is rewritten,
            // so we need to place the full path in the form tag's action attribute
            // or postbacks won't work in rewritten pages.
            if (Utils.IsMono)
            {
                if (name == "action")
                {
                    if (HttpContext.Current.Items["ActionAlreadyWritten"] == null)
                    {
                        value = Utils.AbsoluteWebRoot + value;
                        HttpContext.Current.Items["ActionAlreadyWritten"] = true;
                    }
                }
            }
            else
            {
                if (name == "action")
                {
                    if (HttpContext.Current.Items["ActionAlreadyWritten"] == null)
                    {
                        value = HttpContext.Current.Request.RawUrl;
                        HttpContext.Current.Items["ActionAlreadyWritten"] = true;
                    }
                }
            }

            // Write the attribute
            _innerWriter.Write($" {name}=\"{(encode ? HttpUtility.HtmlEncode(value) : value)}\"");
        }

        /// <summary>
        /// Writes a string to the text string or stream.
        /// </summary>
        /// <param name="value">The string to write.</param>
        public override void Write(string value)
        {
            _innerWriter.Write(value);
        }

        /// <summary>
        /// Writes a character to the text string or stream.
        /// </summary>
        /// <param name="value">The character to write.</param>
        public override void Write(char value)
        {
            _innerWriter.Write(value);
        }

        /// <summary>
        /// Writes a character array to the text string or stream.
        /// </summary>
        /// <param name="buffer">The character array to write.</param>
        /// <param name="index">The index to start writing from.</param>
        /// <param name="count">The number of characters to write.</param>
        public override void Write(char[] buffer, int index, int count)
        {
            _innerWriter.Write(buffer, index, count);
        }

        /// <summary>
        /// Flushes whatever is in the buffer to the underlying stream and also flushes the underlying stream.
        /// </summary>
        public override void Flush()
        {
            _innerWriter.Flush();
        }

        /// <summary>
        /// Closes the writer and releases any resources.
        /// </summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _innerWriter.Dispose();
            }
            base.Dispose(disposing);
        }

        #endregion
    }
}
