namespace Tetas.Web.Helpers
{
    using Microsoft.AspNetCore.Mvc.ModelBinding;
    using Microsoft.AspNetCore.Mvc.Rendering;
    using Microsoft.AspNetCore.Mvc.ViewFeatures;
    using Microsoft.AspNetCore.Razor.TagHelpers;

    [HtmlTargetElement("input", Attributes = "asp-for")]
    [HtmlTargetElement("textarea", Attributes = "asp-for")]
    [HtmlTargetElement("span", Attributes = "asp-validation-for")]
    public class FieldErrorTagHelper : TagHelper
    {
        [HtmlAttributeName("asp-for")]
        public ModelExpression For { get; set; }

        [HtmlAttributeName("asp-validation-for")]
        public ModelExpression ErrorFor { get; set; }

        [ViewContext]
        [HtmlAttributeNotBound]
        public ViewContext ViewContext { get; set; }

        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            var name = ViewContext.ViewData.TemplateInfo.GetFullHtmlFieldName((For ?? ErrorFor).Name);
            var id = $"{TagBuilder.CreateSanitizedId(name, "_")}-error";

            if (ErrorFor != null)
            {
                output.Attributes.SetAttribute("id", id);
                return;
            }

            if (context.AllAttributes["type"]?.Value?.ToString() == "hidden")
            {
                return;
            }

            output.Attributes.SetAttribute("aria-describedby", $"{output.Attributes["aria-describedby"]?.Value} {id}".Trim());
            if (ViewContext.ViewData.ModelState.GetFieldValidationState(name) == ModelValidationState.Invalid)
            {
                output.Attributes.SetAttribute("aria-invalid", "true");
            }
        }
    }
}
