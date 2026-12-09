namespace YAF.Types.Objects;

/// <summary>
/// The answer of an api call that changed an item of the page: the id of the item and its new title.
/// </summary>
public class ReturnClass
{
    /// <summary>
    ///  Gets or sets the id of the changed item (e.g. an album, an image or a multi quote button).
    /// </summary>
    public string Id { get; set; }

    /// <summary>
    ///   Gets or sets the new title or caption of the album or image.
    /// </summary>
    public string NewTitle { get; set; }
}