// --------------------------------------------------------------------------------------------------------------------
// <summary>
//   Code Expression Builder
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace BlogEngine.Core.Compilation
{
    // [PORT-TODO: System.Web.Compilation.ExpressionBuilder, BoundPropertyEntry, ExpressionBuilderContext, ExpressionPrefix, and ExpressionEditor attributes do not exist in ASP.NET Core. The Web Forms expression builder pipeline has no equivalent. This class is stubbed per customer instructions.]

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
    public class CodeExpressionBuilder
    {
        // [PORT-TODO: GetCodeExpression relied on BoundPropertyEntry and ExpressionBuilderContext from System.Web.Compilation which do not exist in ASP.NET Core. The entire Web Forms expression builder pattern is not applicable.]
    }
}
