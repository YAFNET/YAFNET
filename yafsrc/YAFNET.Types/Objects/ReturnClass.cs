namespace YAF.Types.Objects;

/// <summary>
/// The answer of an api call that changed an item of the page: the id of the item.
/// </summary>
public class ReturnClass
{
    /// <summary>
    ///  Gets or sets the id of the changed item (e.g. an album, an image or a multi quote button).
    /// </summary>
    public string Id { get; set; }
}