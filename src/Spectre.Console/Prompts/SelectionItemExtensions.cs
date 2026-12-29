namespace Spectre.Console;

/// <summary>
/// Contains extension methods for <see cref="ISelectionItem{T}"/>.
/// </summary>
public static class SelectionItemExtensions
{
    /// <summary>
    /// Disables the item. A disabled item is rendered with the prompt's
    /// disabled style and cannot be navigated to or selected.
    /// </summary>
    /// <typeparam name="T">The data type.</typeparam>
    /// <param name="item">The item to disable.</param>
    /// <returns>The same instance so that multiple calls can be chained.</returns>
    public static ISelectionItem<T> Disable<T>(this ISelectionItem<T> item)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(item);

        if (item is ListPromptItem<T> node)
        {
            node.IsDisabled = true;
            foreach (var child in node.Traverse(includeSelf: true))
            {
                child.IsSelected = false;
            }
        }

        return item;
    }
}