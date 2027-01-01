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
              const headings = [...document.querySelectorAll('h1,h2,h3,h4,h5,h6')];
              const end = headings[headings.indexOf(heading) + 1];
              const range = document.createRange();
              range.setStartBefore(heading);
              if (end) range.setEndBefore(end);
              else range.setEndAfter(document.body.lastChild);
              const walker = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT), texts = [];
              while (walker.nextNode()) {
                const text = walker.currentNode;
                if (!text.parentElement.closest('script,style') && range.intersectsNode(text)) texts.push(text);
              }
              let firstMark = null;
              for (const text of texts) {
                const index = text.data.toLocaleLowerCase().indexOf(query);
                if (index < 0) continue;
                const block = text.parentElement.closest('p,li,td,th,h1,h2,h3,h4,h5,h6') || text.parentElement;
                const matchesPassage = !excerpt || block.textContent.includes(excerpt) || excerpt.includes(block.textContent.trim().slice(0,35));
                const tail = text.splitText(index);
                tail.splitText(query.length);
                const mark = document.createElement('mark');
                mark.textContent = tail.data;
                tail.replaceWith(mark);
                firstMark ||= mark;
                if (matchesPassage) { mark.scrollIntoView({block:'center'}); return; }
              }
              firstMark?.scrollIntoView({block:'center'});
            })()
            """;
    }
}
