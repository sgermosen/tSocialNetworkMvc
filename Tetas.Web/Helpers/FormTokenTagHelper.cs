namespace Tetas.Web.Helpers
{
    using Microsoft.AspNetCore.Antiforgery;
    using Microsoft.AspNetCore.Mvc.Rendering;
    using Microsoft.AspNetCore.Mvc.ViewFeatures;
    using Microsoft.AspNetCore.Razor.TagHelpers;
    using System;
    using System.Text.Encodings.Web;

    [HtmlTargetElement("form", Attributes = "method,action")]
    public class FormTokenTagHelper : TagHelper
    {
        private readonly IAntiforgery _antiforgery;

        public FormTokenTagHelper(IAntiforgery antiforgery)
        {
            _antiforgery = antiforgery;
        }

        [ViewContext]
        [HtmlAttributeNotBound]
        public ViewContext ViewContext { get; set; }

        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            var method = context.AllAttributes["method"].Value.ToString();
            if (!method.Equals("post", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var tokens = _antiforgery.GetAndStoreTokens(ViewContext.HttpContext);
            var value = HtmlEncoder.Default.Encode(tokens.RequestToken);
            output.PostContent.AppendHtml($"<input type=\"hidden\" name=\"{tokens.FormFieldName}\" value=\"{value}\">");
        }
    }
}
