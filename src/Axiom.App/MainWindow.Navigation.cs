using System.Collections.ObjectModel;
using System.Diagnostics;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Threading;
using AvaloniaEdit;
using AvaloniaEdit.Highlighting;
using Axiom.Core;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal void QueueExternalOpen(string? path) => _externalRequests.Enqueue(path);
    private async Task DrainExternalOpensAsync()
    {
        if (!_startupReady || _busy || _closing || _openingExternal)
        {
            return;
        }

        _openingExternal = true;
        try
        {
            while (!_busy && !_closing && _externalRequests.TryDequeue(out var path))
            {
                await RunAsync(async () =>
                {
                    if (WorkspaceActivation.IsWorkspace(path))
                    {
                        if (WorkspaceActivation.TryGetFolder(path, out var folder))
                        {
                            await SetFolderAsync(folder);
                        }
                        else
                        {
                            _status.Text = "The requested local workspace is unavailable.";
                        }
                    }
                    else if (path is not null)
                    {
                        await OpenAsync(path);
                    }

                    if (WindowState == WindowState.Minimized)
                    {
                        WindowState = WindowState.Normal;
                    }

                    Activate();
                });
            }
        }
        finally
        {
            _openingExternal = false;
        }
    }

    private async Task FollowLinkAsync(Uri uri)
    {
        if (Current is not { Structure: { } structure } tab)
        {
            return;
        }

        if (uri.Scheme.StartsWith("axiom-", StringComparison.Ordinal))
        {
            if (uri.Scheme == "axiom-task")
            {
                if (!_closing && !tab.Editor.IsReadOnly
                    && WorkbenchPreviewTaskRequest.TryParse(uri, tab.Token, out var offset, out var wasChecked)
                    && PreviewTaskToggle.TryToggle(structure, tab.Session.Text, offset, wasChecked, out var replacement))
                {
                    tab.Token = Guid.NewGuid().ToString("N");
                    tab.Editor.Document.Replace(offset, 1, replacement.ToString());
                }
                return;
            }
            var parts = uri.AbsolutePath.Trim('/').Split('/');
            if (parts.Length < 2 || parts[0] != tab.Token || structure.SourceText != tab.Session.Text)
            {
                return;
            }

            if (uri.Scheme == "axiom-destination")
            {
                await NavigateDestinationAsync(Uri.UnescapeDataString(parts[1]), tab);
                return;
            }

            if (!int.TryParse(parts[1], out var number))
            {
                return;
            }

            if (uri.Scheme == "axiom-source")
            {
                tab.Editor.CaretOffset = Math.Clamp(number, 0, tab.Editor.Text.Length);
                tab.Editor.ScrollToLine(tab.Editor.Document.GetLineByOffset(tab.Editor.CaretOffset).LineNumber);
                if (_viewMode.SelectedIndex == 2)
                {
                    _viewMode.SelectedIndex = 0;
                }

                tab.Editor.Focus();
                return;
            }

            if (uri.Scheme != "axiom-link" || number < 0 || number >= structure.Links.Count)
            {
                return;
            }

            await NavigateDestinationAsync(structure.Links[number].Destination, tab);
            return;
        }

        if (uri.Fragment.Length > 0 && (uri.Scheme is "about" or "data" || _html.CurrentNavigation is { } current && uri.GetLeftPart(UriPartial.Path) == current.GetLeftPart(UriPartial.Path)))
        {
            await NavigateDestinationAsync(uri.Fragment, tab);
            return;
        }

        await NavigateDestinationAsync(uri.AbsoluteUri, tab);
    }

    private async Task NavigateDestinationAsync(string    destination
                                              , EditorTab tab)
    {
        if (destination.StartsWith('#'))
        {
            var previous = await CaptureNavigationLocationAsync(tab);
            if (!ReferenceEquals(Current, tab) || !PreviewAtCaretAvailability().Enabled) return;
            var token = tab.Token;
            var encodedToken = System.Text.Json.JsonSerializer.Serialize(token);
            var fragment = System.Text.Json.JsonSerializer.Serialize(Uri.UnescapeDataString(destination[1..]));
            var result = await _preview.InvokeScript($"(() => {{ if (document.documentElement.dataset.linkToken !== {encodedToken}) return false; const heading = document.getElementById({fragment}); if (!heading) return false; heading.scrollIntoView(); return true; }})()");
            if (ReferenceEquals(Current, tab) && tab.Token == token && result?.Trim().Trim('"') == "true")
            {
                _locationHistory.RecordDeparture(previous);
                RefreshFeatureMenus();
            }
            return;
        }

        if (destination.StartsWith("axiom-wiki:"))
        {
            await FollowLocalDocumentLinkAsync(destination, tab, wiki: true);
            return;
        }

        if (WindowsPathLink.IsExplicit(destination))
        {
            await WindowsPathLink.OpenAsync(this, destination);
            return;
        }

        if (Uri.TryCreate(destination, UriKind.Absolute, out var external))
        {
            if (external.Scheme is not "http" and not "https" and not "mailto")
            {
                throw new IOException("Unsupported external link.");
            }

            if (await ChoiceDialog.ShowAsync(this
                                           , "Open external link?"
                                           , "Only open this link if you trust its source. Your browser may contact an external server.\n\n" + external.AbsoluteUri
                                           , "Open link"
                                           , "Cancel") == "Open link")
            {
                Process.Start(new ProcessStartInfo(external.AbsoluteUri) { UseShellExecute = true });
            }

            return;
        }

        if (destination.StartsWith("//") || destination.Contains('\\'))
        {
            throw new IOException("Network-share links are blocked.");
        }

        await FollowLocalDocumentLinkAsync(destination, tab, wiki: false);
    }
}
