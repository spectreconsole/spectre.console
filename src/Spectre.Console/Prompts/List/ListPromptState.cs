namespace Spectre.Console;

internal sealed class ListPromptState<T>
    where T : notnull
{
    private readonly Func<T, string> _converter;

    public int Index { get; private set; }
    public int ItemCount => Items.Count;
    public int PageSize { get; }
    public bool WrapAround { get; }
    public SelectionMode Mode { get; }
    public bool SkipUnselectableItems { get; private set; }
    public bool SearchEnabled { get; }
    public bool IsCancelled { get; private set; }
    public IReadOnlyList<ListPromptItem<T>> Items { get; }
    private readonly IReadOnlyList<int>? _selectableIndexes;

    public ListPromptItem<T> Current => Items[Index];
    public string SearchText { get; private set; }

    public ListPromptState(
        IReadOnlyList<ListPromptItem<T>> items,
        Func<T, string> converter,
        int pageSize, bool wrapAround,
        SelectionMode mode,
        bool skipUnselectableItems,
        bool searchEnabled,
        int initialIndex)
    {
        _converter = converter ?? throw new ArgumentNullException(nameof(converter));
        Items = items;
        PageSize = pageSize;
        WrapAround = wrapAround;
        Mode = mode;
        SkipUnselectableItems = skipUnselectableItems;
        SearchEnabled = searchEnabled;
        SearchText = string.Empty;

        if (SkipUnselectableItems)
        {
            // In leaf mode group headers are unselectable as well.
            // In independent mode only disabled items are skipped.
            _selectableIndexes =
                Items
                    .Select((item, index) => new { item, index })
                    .Where(x => !x.item.IsDisabled && (mode != SelectionMode.Leaf || !x.item.IsGroup))
                    .Select(x => x.index)
                    .ToList()
                    .AsReadOnly();

            Index = _selectableIndexes.Contains(initialIndex) ? initialIndex : _selectableIndexes.FirstOrDefault();
        }
        else
        {
            Index = initialIndex;
        }
    }

    public bool Update(ConsoleKeyInfo keyInfo)
    {
        var index = Index;

        // With search enabled, J and K are search text rather than navigation keys.
        // Navigation stays on the arrow keys, so a search that matches nothing no
        // longer moves the selection. See #2296.
        var navigationKey = SearchEnabled && (keyInfo.Key == ConsoleKey.J || keyInfo.Key == ConsoleKey.K)
            ? ConsoleKey.NoName
            : keyInfo.Key;

        if (SkipUnselectableItems)
        {
            Debug.Assert(_selectableIndexes != null, nameof(_selectableIndexes) + " != null");
            var currentSelectableIndex = _selectableIndexes.IndexOf(index);
            switch (navigationKey)
            {
                case ConsoleKey.UpArrow:
                case ConsoleKey.K:
                    if (currentSelectableIndex > 0)
                    {
                        index = _selectableIndexes[currentSelectableIndex - 1];
                    }
                    else if (WrapAround)
                    {
                        index = _selectableIndexes.LastOrDefault();
                    }

                    break;

                case ConsoleKey.DownArrow:
                case ConsoleKey.J:
                    if (currentSelectableIndex < _selectableIndexes.Count - 1)
                    {
                        index = _selectableIndexes[currentSelectableIndex + 1];
                    }
                    else if (WrapAround)
                    {
                        index = _selectableIndexes.FirstOrDefault();
                    }

                    break;

                case ConsoleKey.Home:
                    index = _selectableIndexes.FirstOrDefault();
                    break;

                case ConsoleKey.End:
                    index = _selectableIndexes.LastOrDefault();
                    break;

                case ConsoleKey.PageUp:
                    if (_selectableIndexes.Count > 0)
                    {
                        var position = WrapAround && Mode == SelectionMode.Independent
                            ? ((_selectableIndexes.Count + ((currentSelectableIndex - PageSize) % _selectableIndexes.Count)) % _selectableIndexes.Count)
                            : Math.Max(currentSelectableIndex - PageSize, 0);
                        index = _selectableIndexes[position];
                    }

                    break;

                case ConsoleKey.PageDown:
                    if (_selectableIndexes.Count > 0)
                    {
                        var position = WrapAround && Mode == SelectionMode.Independent
                            ? (currentSelectableIndex + PageSize) % _selectableIndexes.Count
                            : Math.Min(currentSelectableIndex + PageSize, _selectableIndexes.Count - 1);
                        index = _selectableIndexes[position];
                    }

                    break;
            }
        }
        else
        {
            index = navigationKey switch
            {
                ConsoleKey.UpArrow or ConsoleKey.K => Index - 1,
                ConsoleKey.DownArrow or ConsoleKey.J => Index + 1,
                ConsoleKey.Home => 0,
                ConsoleKey.End => ItemCount - 1,
                ConsoleKey.PageUp => Index - PageSize,
                ConsoleKey.PageDown => Index + PageSize,
                _ => Index,
            };
        }

        var search = SearchText;

        if (SearchEnabled)
        {
            // If is text input, append to search filter
            if (!char.IsControl(keyInfo.KeyChar))
            {
                search = SearchText + keyInfo.KeyChar;

                var item = Items.FirstOrDefault(x =>
                    _converter.Invoke(x.Data).Contains(search, StringComparison.OrdinalIgnoreCase)
                    && (!x.IsGroup || Mode != SelectionMode.Leaf)
                    && !x.IsDisabled);

                if (item != null)
                {
                    index = Items.IndexOf(item);
                }
            }

            if (keyInfo.Key == ConsoleKey.Backspace)
            {
                if (search.Length > 0)
                {
                    search = search.Substring(0, search.Length - 1);
                }

                var item = Items.FirstOrDefault(x =>
                    _converter.Invoke(x.Data).Contains(search, StringComparison.OrdinalIgnoreCase) &&
                    (!x.IsGroup || Mode != SelectionMode.Leaf) &&
                    !x.IsDisabled);

                if (item != null)
                {
                    index = Items.IndexOf(item);
                }
            }

            if (keyInfo.Key == ConsoleKey.Tab && !string.IsNullOrEmpty(SearchText))
            {
                var matches = Items.Select((item, i) => new { Item = item, Index = i })
                    .Where(x =>
                        _converter.Invoke(x.Item.Data).Contains(search, StringComparison.OrdinalIgnoreCase) &&
                        (!x.Item.IsGroup || Mode != SelectionMode.Leaf) &&
                        !x.Item.IsDisabled)
                    .Select(x => x.Index)
                    .ToList();

                if (matches.Count > 0)
                {
                    var matchIndex = matches.IndexOf(Index);

                    if (matchIndex == -1)
                    {
                        index = matches[0];
                    }
                    else
                    {
                        var nextMatchIndex = (matchIndex + 1) % matches.Count;
                        index = matches[nextMatchIndex];
                    }
                }
            }
        }

        index = WrapAround
            ? (ItemCount + (index % ItemCount)) % ItemCount
            : index.Clamp(0, ItemCount - 1);

        if (index != Index || SearchText != search)
        {
            Index = index;
            SearchText = search;
            return true;
        }

        return false;
    }

    internal void Cancel()
    {
        IsCancelled = true;
    }
}