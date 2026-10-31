# Axiom.Ui

One maintained Avalonia UI component source for Axiom and Axiom Markdown. The initial
0.1.1 foundation owns vector icon rendering, grouped menu composition/keyboard
opening, command-menu controls and capability/availability routing. This is the
first ENH-280 slice, not the complete shared window or ENH-281 parity delivery.

The library references Avalonia only. Hosts supply command callbacks, installed
capabilities, contextual availability and policy decisions. Missing capabilities
are not registered and empty groups are omitted. Unavailable commands stay visible
with a reason; invocation reevaluates availability. Hosts still enforce policy and
document safety inside the action/service itself.

Both applications use the same exact-version package mirrored in repository-local
feeds, with source commit and SHA-256 provenance; the component test project builds
the canonical source directly. No sibling
checkout, private service code, network runtime dependency or global feed change is
required to build/run either host. Package publication is separate from application
release publication. Both hosts must validate a common component update before it
is handed off as synchronized UI behavior.
