# Shared UI package source

`ui-feed` mirrors immutable packages built from this repository's `src/Axiom.Ui`.
Both host applications pin exactly the same package; component tests build the
canonical source directly. Ordinary builds need no sibling repository. Source
commit and source/package hashes are retained in the component manifests.

To update the component, advance its version, commit its source, run
`scripts/Publish-SharedUi.ps1`, then use `scripts/Update-SharedUiConsumers.ps1` with
both consumer roots and `-Verify`. Both applications must pass validation and load
the same DLL before the common UI update is handed off. Neither command publishes
an application release or modifies any installed copy.
