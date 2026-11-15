# Axiom.Templates

Shared, UI-neutral support for plain Markdown templates. `PlainTemplateReader` reads only `.md` and `.markdown` files, limits the source to 4 MiB, honors a Unicode BOM and never writes the source. `PlainTemplateExpansion` strips a host-recognized first-line document identity and replaces `{{title}}` and `{{date}}` in one pass; the host supplies identity recognition.
