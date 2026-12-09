namespace YAF.Configuration.Pattern;

/// <summary>
///     A <see cref="RegistryDictionary"/> whose values can be overridden by the values of a second dictionary
///     (<see cref="OverrideDictionary"/>). The board settings use it: the host-wide settings are overridden
///     by the settings of the board.
/// </summary>
public class RegistryDictionaryOverride : RegistryDictionary
{
    /// <summary>
    ///     Gets or sets a value indicating whether <see cref="GetValue{T}(string, T)"/> returns the value of the
    ///     <see cref="OverrideDictionary"/> if it has one (default <see langword="true"/>).
    /// </summary>
    public bool DefaultGetOverride { get; set; } = true;

    /// <summary>
    ///     Gets or sets a value indicating whether <see cref="SetValue{T}(string, T)"/> only sets the value in the
    ///     <see cref="OverrideDictionary"/> (default <see langword="false"/>).
    /// </summary>
    public bool DefaultSetOverride { get; set; }

    /// <summary>
    ///     Gets or sets the dictionary whose values override the values of this dictionary.
    /// </summary>
    public RegistryDictionary OverrideDictionary { get; set; }

    /// <summary>
    ///     Gets the value of a setting; uses the override value if <see cref="DefaultGetOverride"/> is set.
    /// </summary>
    /// <param name="name">
    ///     The name of the setting.
    /// </param>
    /// <param name="defaultValue">
    ///     The value returned when the setting is missing or <see langword="null"/>.
    /// </param>
    /// <typeparam name="T">
    ///     The type of the value.
    /// </typeparam>
    /// <returns>
    ///     The value of the setting, or <paramref name="defaultValue"/>.
    /// </returns>
    public override T GetValue<T>(string name, T defaultValue)
    {
        return this.GetValue(name, defaultValue, this.DefaultGetOverride);
    }

    /// <summary>
    ///     Gets the value of a setting.
    /// </summary>
    /// <param name="name">
    ///     The name of the setting.
    /// </param>
    /// <param name="defaultValue">
    ///     The value returned when the setting is missing or <see langword="null"/>.
    /// </param>
    /// <param name="allowOverride">
    ///     <see langword="true"/> to return the value of the <see cref="OverrideDictionary"/> if it has a non-null one.
    /// </param>
    /// <typeparam name="T">
    ///     The type of the value.
    /// </typeparam>
    /// <returns>
    ///     The value of the setting, or <paramref name="defaultValue"/>.
    /// </returns>
    public virtual T GetValue<T>(string name, T defaultValue, bool allowOverride)
    {
        if (allowOverride
            && this.OverrideDictionary is not null
            && this.OverrideDictionary.ContainsKey(name)
            && this.OverrideDictionary[name] is not null)
        {
            return this.OverrideDictionary.GetValue(name, defaultValue);
        }

        // just pull the value from this dictionary...
        return base.GetValue(name, defaultValue);
    }

    /// <summary>
    ///     Sets the value of a setting; only in the <see cref="OverrideDictionary"/> if <see cref="DefaultSetOverride"/> is set.
    /// </summary>
    /// <param name="name">
    ///     The name of the setting.
    /// </param>
    /// <param name="value">
    ///     The value.
    /// </param>
    /// <typeparam name="T">
    ///     The type of the value.
    /// </typeparam>
    public override void SetValue<T>(string name, T value)
    {
        this.SetValue(name, value, this.DefaultSetOverride);
    }

    /// <summary>
    ///     Sets the value of a setting.
    /// </summary>
    /// <param name="name">
    ///     The name of the setting.
    /// </param>
    /// <param name="value">
    ///     The value.
    /// </param>
    /// <param name="setOverrideOnly">
    ///     <see langword="true"/> to set the value only in the <see cref="OverrideDictionary"/>; otherwise the value is
    ///     set in this dictionary and an existing override value is cleared.
    /// </param>
    /// <typeparam name="T">
    ///     The type of the value.
    /// </typeparam>
    public virtual void SetValue<T>(string name, T value, bool setOverrideOnly)
    {
        if (this.OverrideDictionary is not null)
        {
            if (setOverrideOnly)
            {
                // just set the override dictionary...
                this.OverrideDictionary.SetValue(name, value);
                return;
            }

            if (this.OverrideDictionary.ContainsKey(name) && this.OverrideDictionary[name] is not null)
            {
                // set the overriden value to null/erase it...
                this.OverrideDictionary.SetValue(name, (T)Convert.ChangeType(null, typeof(T)));
            }
        }

        // save new value in the base...
        base.SetValue(name, value);
    }
}