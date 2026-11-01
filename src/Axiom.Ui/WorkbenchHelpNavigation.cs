using System.Text.Json;

namespace Axiom.Ui;

public static class WorkbenchHelpNavigation
{
    public static string Script(string topicKey, string? query = null, string? excerpt = null)
    {
            var fragment = JsonSerializer.Serialize(topicKey);
            var search = JsonSerializer.Serialize(query?.Trim() ?? string.Empty);
            var passage = JsonSerializer.Serialize(excerpt ?? string.Empty);
            return $$"""
                (() => {
                  document.querySelectorAll('mark').forEach(mark => mark.replaceWith(document.createTextNode(mark.textContent)));
                  document.body.normalize();
                  const heading = document.getElementById({{fragment}});
                  if (!heading) return;
                  heading.scrollIntoView();
                  const query = {{search}}.toLocaleLowerCase();
                  if (!query) return;
                  const excerpt = {{passage}};
                  let node = heading, end = heading.nextElementSibling;
                  while (end && !/^H[1-6]$/.test(end.tagName)) end = end.nextElementSibling;
                  while (node && node !== end) {
                    const walker = document.createTreeWalker(node, NodeFilter.SHOW_TEXT), texts = [];
                    while(walker.nextNode()) texts.push(walker.currentNode);
                    for (const text of texts) {
                      const index = text.data.toLocaleLowerCase().indexOf(query);
                      if(index < 0) continue;
                      const tail = text.splitText(index), rest = tail.splitText(query.length);
                      const mark = document.createElement('mark'); mark.textContent = tail.data; tail.replaceWith(mark);
                      if (!excerpt || excerpt.includes(node.textContent.trim().slice(0,35)) || node.textContent.includes(excerpt)) { mark.scrollIntoView({block:'center'}); return; }
                    }
                    node = node.nextElementSibling;
                  }
                })()
                """;
    }
}
