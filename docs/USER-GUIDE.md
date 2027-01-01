# Axiom Markdown User Guide

## Documents

Open `.md` and `.markdown` files with Open or Ctrl+O. **Open Workspace** chooses the root collection of files and folders; a **Folder** inside it can contain zero or more files and nested folders. Filter Workspace Files by name, then click or press Enter to open a match. Ordinary files do not require enrollment or identity markers.

Launching another Markdown file with the same build/state forwards it into the running editor and retains dirty tabs. Different builds cannot share that recovery state; close the older build normally or use the isolated review launcher. This app does not register a file association automatically.

Each document has its own editor, Undo history, cursor, view mode and unsaved marker. Choose Split, Editor or Preview above the document. Ctrl+N creates a new document, Ctrl+S saves, Ctrl+Shift+S saves all, Ctrl+W closes the current tab, and Ctrl+F opens find/replace. Save As chooses another Markdown path. Closing unsaved work offers Save, Discard changes or Cancel.

Ctrl+H also opens find/replace from the editor. Find next searches the current buffer without regard to case, wraps at the end and reports when there is no match. Replace changes a selected match; Replace all is one Undo step. Close leaves the buffer as it is. If the document changes outside the open dialog, close and reopen it before using it again.

In Preview, click a task checkbox or focus it and press Enter or Space to change its marker in the current unsaved buffer. Undo restores the previous marker. An outdated preview cannot apply a task change; wait for the preview to refresh.

Use Format for headings, bold, italic, lists, links, tables, code and hard breaks; Ctrl+B and Ctrl+I format the selection. View controls font size, word wrap and System/Light/Dark appearance. Those presentation preferences persist locally.

Draft recovery protects unsaved buffers in local SQLite without saving document files. On the next launch, choose Recover, Discard draft or Keep for later. Closing the recovery prompt keeps the draft. Recovery is not an independent backup of saved files.

External changes reload a clean buffer. If your buffer is dirty, a shared side-by-side comparison shows your edits and the saved version. Choose Reload disk version, Use my edits or Keep editing. Use my edits preserves your buffer and authorizes a subsequent explicit Save; Keep editing leaves the conflict unresolved and blocks saving over it. External deletion keeps the buffer and directs Save to a new path.

## Preview and trust

Markdown, tables, task lists, fenced code, basic raw HTML and local raster images are supported. Mermaid uses a bundled local runtime with strict settings and follows the active light or dark appearance, including when Appearance is set to System. Local images must be inside the document folder or selected containing folder and cannot traverse linked filesystem ancestors. SVG image embedding and active HTML elements are blocked.

C# fenced blocks labelled `csharp`, `c#` or `cs` receive offline lexical coloring in the editor and preview. Colors follow the selected appearance; other code languages keep their existing presentation. This does not compile or execute code. Very large blocks or blocks exceeding the token limit may remain uncolored without changing their content.

When HTML sanitization removes or changes content, a visible banner says **Preview sanitized**. Details lists the types of changes. Mermaid output cleanup is reported as well. The Markdown source and its unsaved state are not changed by preview sanitization.

Remote images show as blocked. **Review external content** lists exact destinations and explains the connection/privacy risk. **Keep blocked** is the default; **Load for this session** fetches only the displayed raster images without redirects, cookies or credentials. Loaded images are kept in memory for that document session. **Block external content**, closing the tab or externally reloading the file clears them; closing the app also clears trust. New destinations require review. Organization policy can prohibit remote content entirely. The preview webview never loads HTTP(S) resources directly.

Document scripts, event handlers, stylesheets, embedded frames/objects and unsupported markup do not become trusted when you approve images. External links require deliberate confirmation before opening in the system browser. Relative Markdown links open another tab. Basic wiki links resolve as relative paths; classification/title/alias-based knowledge-management lookup is excluded.

## Import and export

File → New unsaved file from template selects a local `.md` or `.markdown` file and opens a review with an editable title and expanded preview. `{{title}}` expands to the title, `{{date}}` to the local creation date (`yyyy-MM-dd`), and other tokens stay literal. A first-line canonical Axiom identity is removed. The source template is never changed; accepting creates a protected unsaved ordinary Markdown buffer without enrolling it. Cancel leaves your tabs and files unchanged. Template reading is limited to 4 MiB, the title to 200 characters and expanded content to 4 Mi characters. The action follows the Import feature control.

File → Import converts local HTML/HTM or DOCX into a new unsaved Markdown document after a conversion preview with warnings. Originals remain unchanged. Supported images travel with the draft and become local companion assets on explicit Save. PDF and OCR import are not implemented in this edition.

Cancel the conversion or its review to keep the existing documents unchanged. Opening an approved conversion protects its unsaved draft before adding the tab; review the warnings and save deliberately when ready.

Use **Insert image** to select a local PNG, JPEG, GIF or BMP, or **Paste clipboard image** to insert a bitmap or one copied local image file. With the editor focused, Ctrl+V inserts a supported local image file copied in File Explorer or a clipboard bitmap; when neither is offered, it pastes ordinary text. An image file is snapshotted at paste time and its original stays unchanged. The image remains in the recoverable working draft until you deliberately save. On Save, Axiom writes it as an owned companion asset and replaces the temporary data URI with a relative Markdown image reference, keeping the saved Markdown compact. A single image is limited to 2 MiB and images in a document to 4 MiB; large bitmaps may need resizing. Selected single-line text becomes the image description. Undo removes the insertion. If an existing owned image has changed or is unavailable, Axiom asks before refreshing its references. Save As to another folder copies the owned assets and retains the originals.

Choose **Review clipboard paste** from Edit or the editor context menu to inspect available text, web/email link, HTML-to-Markdown, bitmap or single local image-file choices. Select a format explicitly; Cancel leaves the buffer unchanged. HTML conversion may simplify formatting and omits active content and images, with warnings. Image choices use a captured snapshot in the recoverable draft; Save deliberately creates owned assets and the original image stays untouched. The review uses the captured clipboard snapshot even if the clipboard later changes.

File → Export captures the current buffer, including unsaved edits, without saving it. Choose HTML, Word DOCX, PDF, text, EPUB or ODT. Warnings report simplified/removed content, including raw HTML reduced to text and unsupported images. Existing outputs require confirmation; open/source documents and application state are protected destinations. Export does not fetch remote images; replace remote images with local files if you need them embedded. Mermaid exports as readable diagram source. Windows PDF uses WebView2 and still needs real-document quality review.

## Git and terminal

Tools → Git changes inspects an existing repository, shows saved/index diffs, stages or unstages selected Markdown files and commits selected staged content with confirmation. Unsaved/conflicted buffers are protected. This UI does not auto-save, fetch, pull or push. Non-Markdown and unsupported repository cases are informational and may require external Git.

Tools → Document history browses Git revisions and compares text. Restoring a revision changes the buffer only after confirmation and protects it for recovery; the file changes only on Save. Set up local Git history explicitly creates a repository without a remote. Checkpoint saved document writes a separate local history checkpoint without committing the branch/index or saving the buffer.

Tools → Embedded terminal opens Windows PowerShell in the selected folder after an explanation. It has your account's permissions and can run arbitrary commands; command buttons prepare text without pressing Enter. Closing it stops its owned shell. Treat commands like commands in any other terminal.

## Feature controls and updates

Tools → Feature controls and policy shows effective controls for Updates, Import, Export, Git, Terminal and RemoteContent. Users can turn capabilities off; administrators can deny them through machine policy. Disabled operations are rejected by the underlying service and relevant menu items are disabled. If terminal access is allowed, arbitrary shell commands remain possible regardless of the app's Git or updater switches.

Installed copies use the separate Axiom-Markdown GitHub feed. Tools → Update settings chooses Stable or Preview and whether to check at startup and every six hours; Apply saves the choice and Cancel leaves it unchanged. Tools → Check for updates runs a manual check and opens a progress window immediately; Cancel or closing it requests cancellation. Downloaded updates wait for a deliberate restart. Save or close dirty documents before restarting. Portable review packages do not install or update themselves. No feed release is published merely by building this repository.

Local data lives under `%LOCALAPPDATA%\AxiomMarkdown`, or the separate review state path printed by its launcher. It includes plaintext recovery drafts, document paths, preferences, diagnostic errors and browser cache; Windows account permissions protect it. No CP service, AI key, backend or model is needed.

Version 0.1.1 reorganizes the maintained source to follow Ben's coding standards. Its document, policy, sanitation-warning and remote-content behavior is intended to remain the same as 0.1.0.

## Familiar Axiom interface (0.2.0)

The top command bar follows original Axiom: New, Open, Save, Reading mode and Settings icons, with File, Edit, Format, Tools, View and Help grouped in the top-left hamburger. Hover over an icon for its name/shortcut; keyboard focus has a visible border. Release Alt or press F10 to focus the hamburger, then press Enter or Space to open it. Alt+F/E/M/T/V/H opens the matching section when that section is present. The title region supports ordinary Windows dragging and caption controls.

Settings (the sun/gear icon, or View → Editor and appearance settings) saves the theme, quiet/rounded menu buttons, editor font size/wrapping, compact/native title bar and navigator/outline visibility. Cancel leaves preferences unchanged. Light, Dark and System are available.

Workspace Files uses a folder tree. Choose **Open Workspace** when no workspace is open; once one is open, use File > Open Workspace to switch it. Expand its branches and single-click a Markdown file to open it; use its disclosure arrow to expand the file's outline. Press Enter on a selected file to open it as well. The filter icon shows/hides the filename filter; filtering matches relative filenames and shows their containing branches. Workspace actions (the ellipsis) refreshes the open workspace. View can hide the navigator.

Right-click a saved Markdown file and choose **Pin** to keep a shortcut at the top of that workspace's file tree. Choose **Unpin** from either copy of the file to remove it. Pins are stored locally per workspace and do not change the saved document, add identity markers or enroll it in a management system. A pin whose file was moved or removed stays visible until you unpin it.

The right rail toggles Outline. Select a heading to move the editor caret to its source. Ctrl+Shift+R toggles reading mode and split editing without changing text. View groups its commands into **Layout and focus**, **Navigation**, **Panels**, **Reading and preview**, **Editor**, and **Appearance and controls** submenus. Resize visible pane dividers as needed.

Tabs retain dirty/conflict indicators and explicit close buttons. The bottom bar shows operation/recovery status, source word count/caret position and the exact version. Sanitization and blocked remote images appear in a separate warning bar with Details and the existing trust choices. These notices do not rewrite your document.

## Context menus and explorer moves (0.2.1)

The top-left hamburger now contains File, Edit, Format, Tools, View and Help. Release Alt or press F10 to focus it; press Enter or Space to open the menu. Alt+F/E/M/T/V/H opens a matching section when available. Right-click in the editor for undo/redo, clipboard actions, find/replace and Markdown formatting. A selection remains selected when you right-click inside it. Shift+F10 or the context-menu key opens the menu for the focused editor or file tree.

Right-click a file/folder in Workspace Files for relevant actions: open, new file/folder, rename, move, duplicate a Markdown file, recycle, copy path, reveal in File Explorer and refresh. Right-click the rendered Preview or an open document tab for the same applicable file actions on that document; tab-only Close and Move tab actions follow in a separate section. Unsaved and external documents omit workspace file actions. Empty folders are visible and can receive moves. Duplicate copies saved text as UTF-8 with a new document identity when applicable; save dirty source documents explicitly first.

Drag a file or folder onto another folder, then review and confirm Move. Drop onto empty tree space to move to the workspace root; hover near an edge to scroll. Folder targets highlight and expand. Escape cancels a drag. The Move context action provides a keyboard/picker alternative.

Save affected documents and resolve conflicts before moving them. Existing destinations, moves outside the workspace, linked paths, self/descendant moves and version-control metadata are rejected. Moving a folder includes its contents; open clean tabs follow the new paths. Relative Markdown and image links are **not automatically rewritten** and may need adjustment after a move. Cancel leaves the operation unapplied.

Recycle requires explicit confirmation and sends items to the Windows Recycle Bin; restore them there. Dirty/conflicted open documents block recycling. Caption icons are now centered; normal native window actions and unsaved-close protection still apply.

## Shared UI development

The development branch uses original Axiom's common title bar, caption controls, vector icons, menu-opening controls and toolbar customization. Shared controls appear when the host supplies their backing capability; unavailable edition features do not create dead controls. Organization-disabled features stay visible with an explanation. Existing editing, Save shortcuts and safety prompts keep their current behavior. Retained review builds are unchanged.

### Document details

File → **Document details** opens a read-only, scrollable view for the active document. It reports the path or unsaved-draft state, saved/dirty/external-conflict state, observed encoding, document identity when present, recovery state, application version and local data path. It is disabled when no document is open and does not save or modify the buffer.

### Customize the toolbar

In the development build, open the main menu → View → Customize toolbar. Check the commands you want to show, select a row and use Move up/Move down to reorder it, and choose Top commands or Side commands. App and workspace controls stay beside the hamburger; document and view controls appear below the title bar or on the side. Apply saves the order, visibility and contextual placement for later launches, including older saved toolbar selections. Cancel, Escape and closing the dialog discard unapplied choices; Reset prepares the default order and top placement, which is saved only by Apply.

Markdown offers Open Workspace, Back/Forward and Settings beside the hamburger when selected. Document and view choices include New, Open, Save, image actions, Reading mode, Scroll Synchronization and Preview at caret below the title bar or on the side. Toolbar customization lists only actions with a backing command; organization-disabled actions remain listed but explain why they are unavailable. A saved choice for an action not currently supplied is preserved when you apply the visible choices. The main menu stays available even when every toolbar command is hidden, so you can reopen customization or use the existing commands/shortcuts. An empty side toolbar collapses completely. Changing the toolbar does not save or discard open documents or change their text, caret or Undo history.

### Appearance and editor settings

The development build uses the same settings dialog and common appearance controls as full Axiom. Open View → Editor and appearance settings for theme, Quiet/Rounded menu style, font size, wrapping, compact/system title bar and offline spelling. Markdown also offers its file-navigator and outline options. Edition-specific controls appear when their functionality is available.

Apply saves the selections. Cancel, Escape and closing the settings window discard unapplied changes. Theme choices take effect after Apply. If you open Customize toolbar inside Settings, applying that smaller dialog updates only the draft: you must also Apply the parent Settings window to save it. Cancelling the parent discards those nested edits. The existing Markdown font-size range remains 10–32; the full edition retains 8–40.

Spelling checks English prose locally and underlines unrecognized words; code blocks and web addresses are excluded. Right-click a marked word for suggestions, Ignore for the current tab, or Add to dictionary for future sessions. In settings, turn checking on or off and edit personal words one per line. Apply saves the dictionary; Cancel leaves it unchanged. Spelling suggestions edit the current buffer and can be undone.

Development shared UI: both editions use the same System/Light/Dark palette and status layout. The bottom bar retains operation messages, recovery state, source statistics and exact version; Full Axiom also contributes its existing progress and document-details controls.

The bottom bar shows work in progress. When a saved-file search is running, its Cancel search control stops that search and retains the query. If an operation fails, the message stays visible while other status messages arrive; choose Details to read it or Dismiss to clear the message. Dismissing a message does not repair the underlying problem.


Development shared commands: the Format menu and editor context menu expose bold, italic, strikethrough, inline code, links, paragraphs, headings 1–3, bullet/number/task lists, fenced code, tables, horizontal rules, callouts and hard line breaks. Changes use the current unsaved buffer and support Undo. Unavailable commands explain their reason; an old folder context cannot apply its action to another folder. Markdown also exposes Cut/Copy/Paste/Select all and Refresh Workspace through the common command binding.

In development builds, choose **File → Command palette** or press **Ctrl+Shift+P**. Search by command name or ID; available shortcuts and reasons for unavailable actions appear in the results. Run or Enter invokes the selection; Cancel or Escape returns to your work. Searching and canceling do not edit or save the document. If the editor source changes while the palette is open, reopen it before applying an editor action.

In development builds, open **View → Keyboard shortcuts**, or find it in the command palette. Set an application binding using Ctrl/Alt/Shift with a letter, digit or F1–F12; leave an editable field blank to remove its binding. Conflicts and reserved keys keep the dialog open with an explanation. Fixed editor/menu entries are read-only so typing, clipboard actions, Undo/Redo, AltGr and menu access remain available.

**Apply** saves the bindings and updates menu gestures, toolbar hints and palette labels. **Reset defaults** stages defaults; choose Apply to save them or Cancel to retain your bindings. Shortcuts are stored separately in this edition's local state. Invalid saved bindings use defaults without rewriting the file. Changing shortcuts does not save a document or discard dirty tabs. Save defaults are Ctrl+S for the current document and Ctrl+Shift+S for all documents; editable bindings change only through an explicit Apply.

Development tabs now use the shared horizontal strip. When many long filenames are open, use the separate scrollbar below the labels; close buttons remain inside the tab row. Right-click a tab, or use Apps/Shift+F10 while its header is focused, for Close and Move tab left/right. View and the command palette also offer left/right movement for the current tab. This slice changes ordering within the current session; drag and remembered ordering are still pending.

A tab's file actions keep that tab as their target. Open its containing workspace to enable the existing file operations; save and resolve conflicts before Rename, Move, Duplicate or Recycle. Copy path and Show in File Explorer remain available for a saved file in the current workspace. Close asks what to do with dirty content; Cancel keeps it open. Tab layout/reordering does not save or replace document text.

Development tab navigation: tap **Ctrl+Tab**, then release Control, to toggle between the two most recently used documents. Hold Control and press Tab repeatedly to traverse a frozen recent order; **Ctrl+Shift+Tab** reverses it. Releasing Control commits the selected document as most recent. Switching restores typing focus to its editor without replacing text or Undo history. **View → Next/Previous document tab** (also in the palette) follows the visible tab order. Closing a tab removes it from subsequent navigation; these dedicated gestures retain menu/editor access protections.

Development tab order: drag a tab header over another tab to change its display order, or use Move tab left/right. Start outside the close button; a small movement threshold separates a drag from an ordinary click. A valid target receives an outline. Ordering is stored separately in local tab-order metadata and applied to recovered tabs or matching files you open explicitly. Reading the metadata does not automatically reopen clean files or change recovery choices. Document text, dirty state and Undo stay with their editor instances. Physical drag behavior still needs native review on an exact application candidate.


## Recent documents (development source)

Choose **File > Recent documents…** or find Recent documents in the command palette. The list shows up to 100 successfully opened or saved paths, newest first. Select a path and choose Open; an already-open document keeps its unsaved text, selection and Undo. Missing files leave your current tab in place and show an explanation. Cancel leaves history unchanged.

**Remove selected** forgets one history entry; **Clear history** forgets the list. Neither deletes files, drafts or open tabs. This history belongs only to Axiom Markdown and does not reopen documents automatically at startup. If history storage fails, the status explains it; the document open/save remains successful.


## Filename filter and active-file navigation (development source)

Choose **File > Show filename filter** or press **Ctrl+Shift+L** to focus the filename query. The filter icon toggles its visibility. Hiding it, including with **Escape**, keeps the query and its visible status indicator; Escape returns focus to the file navigator. Use the **×** beside the query to clear it explicitly. Matching files retain their ancestor folders.

**F5** or **Refresh Workspace** lists current files and reveals the active document without moving focus from the editor. Opening a file or switching tabs also selects its visible file-tree item and expands its ancestors. If the filter hides that file, the status explains it and retains the query. These navigation actions retain unsaved Markdown, caret, selection and Undo.


## List-aware typing and hard breaks (development source)

In a Markdown list, **Enter** continues its bullet or number; task-list continuation starts an unchecked item. Enter on an empty marker leaves the list. **Tab** nests a list item and **Shift+Tab** returns it to the parent level. Selecting whole ordered-list items and pressing **Delete** or **Backspace** removes them and renumbers following siblings. Ordinary text and code retain their normal editing behavior.

**Shift+Enter** inserts a Markdown hard break (two spaces followed by a newline); inside fenced code it inserts a literal newline. Each list or hard-break action is one **Undo** step, retains the editor's selection/caret result, and leaves the document unsaved until you save it. The list transforms preserve LF/CRLF line endings.


## Offline Help (development source)

Choose **Help > Offline User Guide** or press **F1**. Help stays beside your document so you can keep editing. Browse topics or type in **Search Help text** to search headings and guidance without an internet connection. Select a matching passage to bring it into view and highlight the search text. F1 in the file navigator selects filename-filter guidance; in the editor it selects Documents.

Use **−** and **+** to adjust the pane width for this session. **Guided walkthrough** opens the bundled, captioned steps in your default browser; it works offline. **Close Help** restores the prior outline view and returns to the editor. Help in Settings or Recent documents opens the applicable topic in a separate window owned by that dialog. Reading or searching Help does not save your document or replace its selection, Undo or unsaved changes. External destinations and images remain blocked inside Help.

Choose **Help > Diagnostics and local data…** to review the app version, operating system, .NET runtime, process architecture, application folder, local state folder, database presence/size, and log-file count/latest modification time. The report does not read or show document text, log contents, credentials, or database contents.


### Editor options and reset (development source)

Settings offers **Subtle current-line highlight**, **Show spaces, tabs and line endings**, and **Tab width** from1–8 columns. Both editions support font sizes8–40. Markers change the display without changing spaces, tabs or line endings in your source. Existing editors retain their caret, selection, dirty state and Undo.

**Reset editor defaults** stages the default font size, wrapping and editor options. Review the fields, then choose Apply to use/save them or Cancel to keep your prior settings. Reset leaves appearance, menu/title style, toolbar and navigation choices separate. Help/F1 opens the applicable settings guidance.


### Insert symbols and emoji (development source)

Choose **Format > Insert symbol or emoji** or find the command in the palette. Search by name or glyph, use Up/Down to select a result, then Enter or Insert. Escape/Cancel leaves the document unchanged. The complete glyph replaces the selected text and is one Undo step; insertion does not save the document. If the buffer changes while the picker is open, reopen it for the current source. Choose writable body text outside the document identity line.


### Preview annotations and single line breaks (development source)

Settings offers **Show Go to editor navigation in Preview** and optional source-line labels beside those links. Hiding navigation also hides its labels; the label preference is retained for later. **Preserve single line breaks in Preview and exports** chooses whether an ordinary single source newline is displayed as a line break. These choices change preview/export presentation, not Markdown text or saved line endings.

Apply saves the choices. Reset editor defaults stages preview defaults too; Cancel keeps the previous values. Export captures both the current unsaved buffer and its line-break choice before asking for the output path.


### Preview at the caret (development source)

Choose **View > Show preview at editor caret**, use the command palette, or click the target-shaped **Preview at caret** toolbar button. It brings the caret's Markdown block into view without moving your source caret or selection, changing Undo or saving the document. Show the preview and let the current document render first; stale or hidden previews are unavailable.

New default toolbars include the action. Existing saved toolbar choices remain yours; use Customize toolbar to enable the new item or reset the toolbar defaults.

### Synchronized editor and preview scrolling

In split view, choose View > Reading and preview > Toggle synchronized scrolling, use the command palette, or use the checked synchronization button below the top chrome (or on the side if configured). Its checked state shows whether the session choice is on. When enabled, scrolling the editor positions the corresponding preview block, and scrolling the preview positions the editor at its source. The toggle starts off for a new session; turn it off for independent reading. Editor-only, Preview-only and reading views pause synchronization without changing the stored choice. Scrolling does not move the caret, replace the selection, save the document or change Undo history. The preview must finish rendering the current document before synchronization resumes. Existing customized toolbars keep their choices; toolbar customization can add the synchronization button.

### Back and Forward between document locations

After following a local document link or a heading in the current preview, use View > Navigate back/forward, the toolbar controls, or Alt+Left/Right. History returns to the saved source caret and preview location while retaining unsaved working buffers and Undo. A new local navigation clears the forward branch. Missing or inaccessible files are skipped with status feedback; navigation does not recreate them or close their dirty tabs. History lasts for the session and clears when you change the open workspace. Refreshing that workspace retains it. Existing customized toolbars keep their choices; customization can add Back and Forward.

### Local links, heading fragments and wiki targets in Markdown edition

Relative links such as `Nested/Target.md#live-heading` open the target's current working buffer and move to that heading. Missing headings offer Open document or Cancel; missing files are reported without creating them. Wiki links such as `[[Target]]`, `[[Document title#Heading text]]` and explicit folder-relative paths use local file names, current document titles and existing document identities. If several documents match, choose one explicitly or cancel. No target is selected automatically. Duplicate heading text requires an exact heading anchor. Classification metadata aliases are outside Markdown edition.

For a saved source inside the open workspace, links must stay inside that workspace. A saved source outside it uses its own parent folder as its local scope. An unsaved document can follow explicit relative targets when a workspace is open; otherwise save it or open a workspace first. Following links never saves dirty buffers or inserts an identity marker. Back/Forward retains the previous locations. Linked folders/files and inaccessible targets are excluded; incomplete folder discovery does not claim a unique wiki name. External web/mail links still require confirmation.


### Open a linked folder or file in Windows

Use a `file:///` link with a Windows drive letter and forward slashes. Encode spaces as `%20` and literal `#` signs as `%23`.

```markdown
[Project folder](file:///C:/Project%20Files/)
[Open report](file:///C:/Project%20Files/Report.pdf)
```

Click the link in Preview and choose **Open in Windows**. Folders open in File Explorer. Files open in their Windows default app. The path can be outside the workspace. Ordinary relative Markdown links still use Axiom navigation.

### Current-document outline and structure

The outline shows the current unsaved document's headings with heading-level markers and indentation. Markdown edition opens it through View > Document outline or its outline tool button. Full Axiom retains its Outline tab and existing heading navigation. If the source changes before a selection is used, the outline refreshes; choose the current heading again. Navigation returns focus to the source editor.

Choose **View → Navigation → Document structure** or the command palette in Markdown edition to browse headings, sections, tasks, links, code and tables. Full Axiom retains its existing Document structure command. Each entry shows its source line, column and length. Select an entry and choose Show source to select its exact current Markdown span, or Close to leave the editor selection alone. A removed/ambiguous node or changed active document is refused. Browsing uses working buffers and does not save files or change Undo history.

### Search saved Markdown contents

In Markdown edition, open a workspace, then choose **View → Navigation → Search workspace contents**, Ctrl+Shift+F, or the search tool button. Full Axiom retains its local search area in Discovery. Enter literal text and choose Search or press Enter. Results show the file, matching line excerpt and line number; matching ignores letter case. Search reads saved Markdown and leaves unsaved drafts alone. Unreadable paths are reported in the search status.

Select a result and choose Open match, press Enter in the results list, or double-click it. Existing dirty tabs are retained. If that saved match has changed in the working buffer, the app explains this instead of selecting unrelated text. Missing targets are reported without creating files. Cancel stops the current search; starting a newer query or changing folders prevents older results from replacing the current view.

Markdown's Close button hides the search pane while retaining its query/results for the session. Help temporarily replaces the search pane; closing Help returns to the retained search. No CP connection, indexing setup, network search or automatic save is needed for local content search.

### Compact workbench spacing

Settings offers Compact workbench spacing in both editions. Markdown edition also provides View > Toggle compact workbench spacing and the command palette action; Full Axiom retains its existing compact-density viewing command. Choose normal or compact spacing and Apply to save the preference. Cancel leaves it unchanged.

Compact spacing reduces toolbar padding and tab-label size in top and side placements. The source editor's font setting is independent. Switching density does not change documents, caret/selection, Undo or toolbar visibility/order. The preference is retained for the next session.

### Pane resizing, saved layout and reset

Markdown edition retains file-navigator, outline, content-search and Help widths plus the editor/preview split ratio. Resize a splitter with the pointer or its Left/Right keys; finishing the resize saves the layout. Hiding a pane, changing editor/preview mode or switching tabs keeps the preferred size. Outline and search keep independent widths. Help temporarily uses the tool area and returns to the previous primary pane when closed.

The next session restores pane sizes and visibility. This does not reopen documents or persist search queries/results. Smaller windows constrain the effective widths while retaining preferred sizes. Choose View > Reset pane layout to restore pane defaults and an equal editor/preview split; the current editor mode, document contents, dirty buffers, Undo and presentation choices remain intact. Full Axiom retains its existing layout storage and reset command through the same geometry helpers.

### Fullscreen, Zen and presentation

View offers FullScreen (F11 toggles), Zen, Presentation and Exit focused/full-screen view. Zen shows the active source; Presentation shows Preview with Previous page and Next page. Both hide the tabs, navigator and toolbars while retaining a visible Exit view — Esc button and the status footer. Escape and F11 also work inside Preview. Fullscreen changes the window state while retaining the workbench.

These modes are temporary. Exit restores the preceding window/layout and editor/reading choice, side-toolbar placement and open Help pane. Pane sizes, saved preferences, source, selection, Undo and protected unsaved work remain independent. Presentation returns to the preceding editor scroll position. Opening Help, search, settings or the main menu exits the temporary mode to expose those controls; page buttons scroll only the current preview. A restart uses the normal workbench.

### Contextual file-action row

When a workspace is open, the down arrow beside the main toolbar shows file actions; the up arrow hides the entire row, including its separator. The arrow is absent when no workspace file menu is available. View > Show or hide file actions and the command palette offer the same choice. The row starts collapsed and remembers your choice. Its toggle stays on the top toolbar when other commands move to the side.

The row names its target. Select a file or folder in Workspace Files for its available actions; without a selection, the actions create a new file/folder in the workspace or refresh it. Files additionally offer Open and Duplicate. The row and right-click menu use the same actions and confirmations. A button keeps its captured target, and a changed workspace or missing target prevents execution. Save affected documents and resolve conflicts before moving, duplicating or recycling. Copy path copies text; a file clipboard workflow remains separate.

Zen and Presentation temporarily hide this row. Exiting restores your expanded/collapsed choice. Changing the row does not save Markdown, alter selection or clear Undo.

### Tool rail

The right edge offers registered tools: document outline, folder content search, the offline User Guide and Reset pane layout. Outline and search share the right pane; Help temporarily overlays them. Reset restores the normal pane defaults while retaining documents and the editor/reading choice. Unavailable actions are disabled with an explanation. The rail scrolls when space is short, and its buttons support keyboard focus. It occupies no column when no tools are registered. Full Axiom retains its additional backed modules in the same shared rail; those modules are not added to Markdown.

### Move a saved tab into a workspace folder

Drag a saved Markdown tab onto a folder in Workspace Files, or onto the tree's blank workspace-root area, to move its saved file. Dragging onto another tab continues to reorder tabs. The folder receives target feedback and the drop asks you to confirm the exact source and destination. Cancel leaves the file and open document in place.

Save the source tab and resolve its conflicts first. Unsaved tabs, existing destination names, linked paths, application state and version-control metadata are refused. A source changed outside Axiom after review is refused without overwriting a destination. The move preserves the saved file's bytes and the open editor document, selection, Undo/Redo, reading choice and tab order. Recent-document and tab-order paths follow the move; unrelated dirty tabs remain open without being saved.

Relative links are retained as written and may need adjustment after a move. This workflow does not provide Full Axiom's reference-repair or deleted-document management browser. Physical drag/drop gestures and screen-reader/DPI acceptance remain part of exact-candidate review.

Longer saved-file paths now retain their remembered tab order. If remembered-order storage reaches its size limit, Axiom keeps the previous saved order and reports the problem; open documents remain available.

### Select several workspace items

Use Ctrl+click to toggle items and Shift+click to select a range. With the tree focused, Ctrl+Space toggles the focused item; Shift+Up/Down extends or contracts a visible range. The selection count counts top-level items: a selected folder already includes its selected descendants. Right-clicking a selected member keeps the group; blank-space context clears it. Refresh preserves available selected paths and expanded folders.

The file-action row and context menu offer backed actions for the captured group. In Markdown these are Open, Move and Windows Recycle. Open includes Markdown files under selected folders and retains existing working buffers. Save affected files and resolve conflicts before Move or Recycle; files changed outside Axiom must also be resolved. Move asks for a destination inside the workspace, and mutations ask for confirmation. Folders include descendants hidden by filtering. Relative links remain as written.

A move preserves open editor documents, caret/selection, Undo/Redo, reading choices and tab order; recent paths follow the move. Recycle closes affected clean tabs and sends files to Windows Recycle Bin. Unrelated dirty documents remain open without being saved. If a batch stops, its result names completed operations and remaining sources; completed operations stay completed. Restore recycled files through Windows.

### Copy saved items, paste snapshots and show files in Explorer

Copy saved item captures one saved Markdown file or a folder, including attachments and empty folders. It uses an in-memory Axiom snapshot, so unsaved edits are excluded and the system clipboard is not used. Paste saved item asks for a new workspace location and confirmation; existing files and folders are never replaced. Cancel leaves everything in place. A successful Copy replaces the previous snapshot; a failed Copy retains it. Snapshots are limited to1024 nested entries and64MiB, and Markdown must be valid UTF-8.

Copied documents with an existing identity receive fresh IDs on each paste. BOM/line endings, other Markdown content, attachments and original working buffers are retained. Links remain as written, including identity links that may still point to the originals; review them after copying. Full Axiom keeps its additional reference-copy policies. Application state, linked paths and version-control metadata cannot be copied or pasted through this workflow.

Copy path separately puts the saved item's path on the system text clipboard. On Windows, Show in File Explorer selects the exact file or folder; the root actions also offer Show workspace in File Explorer. Names containing spaces and commas are supported.

### Headings beneath workspace files

Use the disclosure arrow beside a Markdown file in Workspace Files to load its nested H1–H6 headings. Single- or double-clicking the filename opens the document without toggling the outline; use the disclosure arrow to expand or collapse it. Expand/collapse individual headings to browse a section; collapsed choices survive refresh in the same workspace. Filename filtering expands matching folders without loading every file's outline. An open document's outline uses its current working text, including unsaved edits.

Double-click a heading or select it and press Enter to navigate to its current source location. Navigation keeps your working text, Undo history and saved file unchanged. If the source changed, Axiom relocates a uniquely matching heading; a missing or ambiguous match asks you to choose from the refreshed outline instead of using an old offset. Back/Forward can return to the departure location.

Headings are navigation items, not file-operation selections or drop folders. Their context menu targets the containing document. If headings cannot be loaded, collapse and expand the document to retry. Switching workspaces clears its heading expansion cache.

### Editor context menu

Right-click selected text to keep that selection, or right-click elsewhere to place the caret at that source position. Shift+F10 or the context-menu key opens the editor menu after key release without relocating the selection. Available commands appear in History, Clipboard, Format, Paragraph, Lists, Insert and, when backed, Search groups. **Paste image** inserts from the clipboard immediately; **Image…** opens the file picker. Unsupported actions and empty groups are omitted; temporarily unavailable actions explain why.

Formatting uses the captured selection and remains undoable through History. Dismissing the menu returns focus and the unchanged selection, including a rectangular selection. Select all keeps its newly selected text. If you switch tabs or the document changes while a menu is outstanding, open a fresh menu instead; the old action cannot edit another buffer. These menu actions do not save Markdown or clear recovery/Undo history.

### Save As with imported images

Saving a document with Axiom's imported image references into a different folder now creates its owned image assets beside the new Markdown file. The original Markdown and images stay in place. Save As within the same folder reuses its existing owned images.

If a managed image is missing, changed or redirected outside its generated asset folder, Save As stops and retains the current draft/path and existing destination. Reimport the image before trying again. Axiom validates image integrity and size; managed images are limited to2MiB each and4MiB total. Handwritten image links and ordinary relative links remain as written and may need your adjustment after Save As.

### Open a workspace from Windows File Explorer

Open **Explorer workspace menu…** in the edition you want to use. When you switch back to Axiom with Alt+Tab, the open dialog remains part of the Axiom window. Choose **Use Axiom Full** or **Use Axiom Markdown**, as shown in that edition. In File Explorer, right-click an existing local folder and choose **Open As Axiom Workspace**. Depending on Windows, check **Show more options** if needed.

To switch editions, open the other edition and choose its **Use Axiom** button. To remove the command, choose **Remove Explorer command**. Axiom uses the usual workspace switch behavior and keeps the existing Markdown file association.
In Axiom Markdown, find this setting under **View → Appearance and controls**.


## Work-streams

Open a workspace, then use the Work-stream selector in Workspace Files. General is available in every workspace. Select **Create…** and choose **Start empty** or **Use current open tabs**. The second option shares open documents without copying their contents. Switch from the selector, or use **Manage…** to rename, reorder or delete a stream. General is always available.

A work-stream remembers tab order and the selected tab. Unsaved tabs, including untitled documents, remain open in the background when you switch. A stream with a draft shows **Unsaved edits**. If you delete the last stream that holds an open draft, the draft moves to General with its edits intact. Files you open from outside the workspace stay visible across switches.

Open the same workspace again to restore its last stream. Axiom reports unavailable files and restores the tabs it can open. Saving and responding to recovery prompts still work through the normal editor commands.
