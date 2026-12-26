namespace Tetas.Web.Helpers
{
    using Microsoft.AspNetCore.Mvc.ViewFeatures;
    using Microsoft.AspNetCore.Razor.TagHelpers;

    [HtmlTargetElement("icon", TagStructure = TagStructure.WithoutEndTag)]
    public class IconTagHelper : TagHelper
    {
        private readonly IFileVersionProvider _versions;

        public IconTagHelper(IFileVersionProvider versions)
        {
            _versions = versions;
        }

        public string Name { get; set; }

        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            var href = _versions.AddFileVersionToPath("", "/icons.svg");
            var css = output.Attributes.TryGetAttribute("class", out var value) ? $"icon {value.Value}" : "icon";

            output.TagName = "svg";
            output.TagMode = TagMode.StartTagAndEndTag;
            output.Attributes.SetAttribute("class", css);
            output.Attributes.SetAttribute("aria-hidden", "true");
            output.Content.SetHtmlContent($"<use href=\"{href}#{Name}\"></use>");
        }
    }
}
