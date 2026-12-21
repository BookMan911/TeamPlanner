using Microsoft.AspNetCore.Razor.TagHelpers;

namespace TeamPlanner.TagHelpers
{
    [HtmlTargetElement("account-menu")]
    public class AccountMenuTagHelper : TagHelper
    {
        public string? UserName { get; set; }
        public string? UserEmail { get; set; }

        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            var name = string.IsNullOrWhiteSpace(UserName) ? "Guest" : UserName!;
            var email = UserEmail ?? "";

            var initials = "?";
            var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2)
                initials = $"{parts[0][0]}{parts[1][0]}".ToUpper();
            else if (name.Length > 0)
                initials = name[0].ToString().ToUpper();

            output.TagName = "div";
            output.TagMode = TagMode.StartTagAndEndTag;
            output.Attributes.SetAttribute("class", "account-menu-container");

            var emailBlock = string.IsNullOrEmpty(email)
                ? ""
                : $"<div class=\"account-email\">{email}</div>";

            output.Content.SetHtmlContent($@"
<button type=""button"" class=""account-menu-button"" onclick=""toggleAccountMenu(event)"">
    <svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" fill=""none""
         stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round"">
        <path d=""M20 21v-2a4 4 0 0 0-4-4H8a4 4 0 0 0-4 4v2""></path>
        <circle cx=""12"" cy=""7"" r=""4""></circle>
    </svg>
</button>

<div id=""accountDropdown"" class=""account-dropdown"" style=""display:none;"">
    <div class=""account-header"">
        <div class=""account-avatar"">{initials}</div>
        <div class=""account-info"">
            <div class=""account-name"">{name}</div>
            {emailBlock}
        </div>
    </div>

    <div class=""dropdown-divider""></div>

    <a href=""/profile"" class=""dropdown-item"">
        <svg class=""dropdown-icon"" xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" fill=""none""
             stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round"">
            <path d=""M20 21v-2a4 4 0 0 0-4-4H8a4 4 0 0 0-4 4v2""></path>
            <circle cx=""12"" cy=""7"" r=""4""></circle>
        </svg>
        <span>Profile</span>
    </a>

    <a href=""/settings"" class=""dropdown-item"">
        <svg class=""dropdown-icon"" xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" fill=""none""
             stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round"">
            <circle cx=""12"" cy=""12"" r=""3""></circle>
            <path d=""M19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 0 1 0 2.83 2 2 0 0 1-2.83 0l-.06-.06a1.65 1.65 0 0 0-1.82-.33 1.65 1.65 0 0 0-1 1.51V21a2 2 0 0 1-2 2 2 2 0 0 1-2-2v-.09A1.65 1.65 0 0 0 9 19.4a1.65 1.65 0 0 0-1.82.33l-.06.06a2 2 0 0 1-2.83 0 2 2 0 0 1 0-2.83l.06-.06a1.65 1.65 0 0 0 .33-1.82 1.65 1.65 0 0 0-1.51-1H3a2 2 0 0 1-2-2 2 2 0 0 1 2-2h.09A1.65 1.65 0 0 0 4.6 9a1.65 1.65 0 0 0-.33-1.82l-.06-.06a2 2 0 0 1 0-2.83 2 2 0 0 1 2.83 0l.06.06a1.65 1.65 0 0 0 1.82.33H9a1.65 1.65 0 0 0 1-1.51V3a2 2 0 0 1 2-2 2 2 0 0 1 2 2v.09a1.65 1.65 0 0 0 1 1.51 1.65 1.65 0 0 0 1.82-.33l.06-.06a2 2 0 0 1 2.83 0 2 2 0 0 1 0 2.83l-.06.06a1.65 1.65 0 0 0-.33 1.82V9a1.65 1.65 0 0 0 1.51 1H21a2 2 0 0 1 2 2 2 2 0 0 1-2 2h-.09a1.65 1.65 0 0 0-1.51 1z""></path>
        </svg>
        <span>Settings</span>
    </a>

    <div class=""dropdown-divider""></div>

    <form method=""post"" action=""/?handler=Logout"" class=""m-0"">
        <button type=""submit"" class=""dropdown-item logout-item"">
            <svg class=""dropdown-icon"" xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" fill=""none""
                 stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round"">
                <path d=""M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4""></path>
                <polyline points=""16 17 21 12 16 7""></polyline>
                <line x1=""21"" y1=""12"" x2=""9"" y2=""12""></line>
            </svg>
            <span>Logout</span>
        </button>
    </form>
</div>");
        }
    }
}