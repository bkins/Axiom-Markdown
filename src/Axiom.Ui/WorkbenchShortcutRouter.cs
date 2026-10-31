using Avalonia.Input;

namespace Axiom.Ui;

public static class WorkbenchShortcutRouter
{
    public static string? Find(IReadOnlyDictionary<string, string?> bindings, KeyEventArgs eventArgs)
    {
        if (eventArgs.KeyModifiers.HasFlag(KeyModifiers.Meta))
        {
            return null;
        }
        var key = eventArgs.Key.ToString();
        if (key.Length == 2 && key[0] == 'D' && char.IsDigit(key[1]))
        {
            key = key[1..];
        }
        var gesture = string.Join('+', new[]
        {
            eventArgs.KeyModifiers.HasFlag(KeyModifiers.Control) ? "Ctrl" : null
          , eventArgs.KeyModifiers.HasFlag(KeyModifiers.Alt) ? "Alt" : null
          , eventArgs.KeyModifiers.HasFlag(KeyModifiers.Shift) ? "Shift" : null
        }.OfType<string>().Append(key));
        return bindings.FirstOrDefault(binding => binding.Value == gesture).Key;
    }
}
