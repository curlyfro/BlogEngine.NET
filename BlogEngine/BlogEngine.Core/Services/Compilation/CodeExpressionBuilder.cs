// --------------------------------------------------------------------------------------------------------------------
// <summary>
//   Code Expression Builder
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace BlogEngine.Core.Compilation
{
using System.CodeDom;
using Microsoft.AspNetCore.SystemWebAdapters;

    /// <summary>
    /// Code Expression Builder
    /// </summary>
    /// <example>
    /// page.aspx:
    ///     &lt;asp:CheckBox id="chk1" runat="server" Text='&lt;%$ code: DateTime.Now %&gt;' /&gt;
    /// web.config:
    ///     &lt;compilation debug="true"&gt;
    ///         &lt;expressionBuilders&gt;
    ///             &lt;add expressionPrefix="code" type="WebApp.Compilation.CodeExpressionBuilder, WebApp" /&gt;
    ///         &lt;/expressionBuilders&gt;
    ///     &lt;/compilation&gt;
    /// </example>
    [System.AttributeUsage(System.AttributeTargets.Class)]
    public class ExpressionPrefixAttribute : System.Attribute
    {
        public ExpressionPrefixAttribute(string prefix)
        {
            Prefix = prefix;
        }

        public string Prefix { get; }
    }

    [System.AttributeUsage(System.AttributeTargets.Class)]
    public class ExpressionEditorAttribute : System.Attribute
    {
        public ExpressionEditorAttribute(string editorTypeName)
        {
            EditorTypeName = editorTypeName;
        }

        public string EditorTypeName { get; }
    }

    [ExpressionPrefix("Code")]
    [ExpressionEditor("BlogEngine.Core.Compilation.Design.CodeExpressionEditor, BlogEngine.Core")]
    public class CodeExpressionBuilder
    {
        #region Public Methods

        /// <summary>
        /// When overridden in a derived class, returns code that is used during page execution to obtain the evaluated expression.
        /// </summary>
        /// <param name="entry">
        /// The object that represents information about the property bound to by the expression.
        /// </param>
        /// <param name="parsedData">
        /// The object containing parsed data.
        /// </param>
        /// <param name="context">
        /// Contextual information for the evaluation of the expression.
        /// </param>
        /// <returns>
        /// A <see cref="T:System.CodeDom.CodeExpression"/> that is used for property assignment.
        /// </returns>
        public CodeExpression GetCodeExpression(
            object entry, object parsedData, object context)
        {
            var boundPropertyEntry = (dynamic)entry;
            return new CodeSnippetExpression(boundPropertyEntry.Expression.Trim());
        }

        #endregion
    }
}
