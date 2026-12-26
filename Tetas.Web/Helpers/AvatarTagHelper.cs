namespace Tetas.Web.Helpers
{
    using Microsoft.AspNetCore.Razor.TagHelpers;
    using System.Text.Encodings.Web;
    using Tetas.Common.ViewModels;

    [HtmlTargetElement("avatar", TagStructure = TagStructure.WithoutEndTag)]
    public class AvatarTagHelper : TagHelper
    {
        public PersonModel Person { get; set; }

        public string Size { get; set; }

        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            output.TagName = "span";
            output.TagMode = TagMode.StartTagAndEndTag;
            output.Attributes.SetAttribute("class", string.IsNullOrEmpty(Size) ? "avatar" : $"avatar {Size}");
            output.Attributes.SetAttribute("data-tone", Person?.Tone ?? 0);
            output.Attributes.SetAttribute("aria-hidden", "true");

            if (string.IsNullOrEmpty(Person?.PictureUrl))
            {
                output.Content.SetContent(Person?.Initials ?? "?");
            }
            else
            {
                output.Content.SetHtmlContent($"<img src=\"{HtmlEncoder.Default.Encode(Person.PictureUrl)}\" alt=\"\" loading=\"lazy\">");
            }
        }
    }
}
