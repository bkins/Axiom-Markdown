# Axiom Markdown workspace and file-action UI follow-up

_Source implementation for AXIOM-IN-064 / ENH-341–344. Human review and release placement remain separate._

## Workspace language

The opened root is a Workspace. A Folder is a directory inside it containing zero or more files and nested folders. The navigator offers Open Workspace only before a workspace is selected; the File menu and top app control retain Open Workspace for switching. The existing `folder.open` command ID and workspace path storage stay intact for preference and shortcut compatibility. A standalone external file remains separate from the active workspace.

## Chrome and contextual actions

Toolbar preferences retain command IDs and order. At presentation time, Open Workspace, Back, Forward and Settings are the only customizable commands placed in top chrome. Document and view commands occupy the row below it or the side command panel according to the saved placement. This migration preserves old saved selections without placing Save, image, reading or preview commands beside the hamburger. The file-action visibility control remains in top chrome only while a workspace has a file menu; opening a workspace restores the control without changing the saved expand/collapse choice. The contextual file row retains command contributions and captured targets, but displays icons instead of text and exposes the command and target in its tooltip and automation name; no file path is rendered in the row.

Scroll Synchronization is a checked ToggleButton below top chrome or on the side. Its state comes from the existing session controller. When split Preview is not current, the control is unavailable while retaining the stored checked state. View/menu commands refresh the same state.

## One file menu on three surfaces

Workspace Files, saved-file tabs and the rendered native Preview use the same `BuildExplorerCommands` contribution list and menu presenter. The tab adds Close and Move tab controls after a separator. A tab or Preview command captures its document path and workspace; execution rechecks that the tab, path and workspace are still current. Dirty/conflicted files cannot run the existing file-mutation commands from tab or Preview. Unsaved or external files omit workspace file actions.

WebView2 raises `ContextMenuRequested` for rendered content when default context menus are enabled. The Preview host handles that event and opens the app's file menu; Help and other native browser surfaces continue to suppress their default menus. Preview link navigation and resource trust still use their existing handlers. The native right-click test uses WebView2 input dispatch, not a synthetic Avalonia context event.

## Verification and boundaries

Source Release build passed with no warnings. The Release solution suite passed 442/442, including Markdown 265/265 and shared UI 169/169. Standards audit checked 574 maintained C# files with no findings; responsibilities and code style were also reviewed manually. The native tab, file-action and scroll probes passed; the AXIOM-IN-064 native probe passed all 13 checks, including rendered Preview right-click, matching explorer/tab/Preview command IDs, toolbar placement, icon-only row, workspace entry visibility, checked scroll state and unchanged saved source. These are source-build results, not an exact packaged candidate, physical pointer/DPI review or Ben's acceptance of 0.3.1.

No Full Axiom source or shared Axiom.Ui package changed. A future exact candidate needs its own version, package manifest, review checklist and human/Security review. The retained 0.3.1 candidate is unchanged.

The older broad `--review-probe` crashes after its light-theme screenshot in `Avalonia.Controls.TopLevelHost.ArrangeOverride`. The exact frozen 0.3.1+ab752a8caedc payload reproduces the same crash at the same checkpoint. This does not establish an AXIOM-IN-064 regression or an ordinary user-flow crash; ENH-345 owns the separate probe investigation. The focused native checks above remain the evidence for this source change.
