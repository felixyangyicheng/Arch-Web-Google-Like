using System;
using Microsoft.AspNetCore.Components;

namespace Google_Like_Blazor.Components
{
	public partial class SearchBarItem
	{

            /// <summary>
            /// chaine de caractère de recherche
            /// </summary>
            public string SearchTerm { get; set; } = string.Empty;
            /// <summary>
            /// Parametre: notification de chaine de caractère de recherche
            /// </summary>
            [Parameter]
            public EventCallback<string> OnSearchChanged { get; set; }

            // Manual bind: @bind-value:event="oninput" + @oninput on the same element
            // is a Razor error (RZ10008). @value + @oninput gives per-keystroke updates.
            private async Task OnInputAsync(ChangeEventArgs e)
            {
                SearchTerm = e.Value?.ToString() ?? string.Empty;
                await OnSearchChanged.InvokeAsync(SearchTerm);
            }

        

    }

}
