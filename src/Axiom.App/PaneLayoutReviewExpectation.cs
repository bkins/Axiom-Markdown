using Axiom.Core;

namespace Axiom.App;

internal sealed record PaneLayoutReviewExpectation(MarkdownWorkbenchLayout Layout
                                                 , bool                    ShowFileNavigator
                                                 , bool                    ShowOutline
                                                 , string                  FixturePath
                                                 , string                  SavedMarkdown);
