namespace CoreEssentials.GameSystems.EntitySystems.EntityOOPSystem.Components.BuiltIn;

/// <summary>Horizontal alignment of a GUI component within its canvas.</summary>
public enum HorizontalAlignment
{
    /// <summary>Align to the left edge of the canvas.</summary>
    Left,
    /// <summary>Center horizontally within the canvas.</summary>
    Center,
    /// <summary>Align to the right edge of the canvas.</summary>
    Right,
    /// <summary>Stretch to fill the available horizontal space in the canvas.</summary>
    Stretch,
}

/// <summary>Horizontal alignment of text inside a button's box. Distinct from <see cref="HorizontalAlignment"/>, which positions the widget on its canvas.</summary>
public enum TextHorizontalAlignment
{
    /// <summary>Align text to the left edge of the button's box.</summary>
    Left,
    /// <summary>Center text horizontally within the button's box.</summary>
    Center,
    /// <summary>Align text to the right edge of the button's box.</summary>
    Right,
}

/// <summary>Vertical alignment of text inside a button's box. Distinct from <see cref="VerticalAlignment"/>, which positions the widget on its canvas.</summary>
public enum TextVerticalAlignment
{
    /// <summary>Align text to the top edge of the button's box.</summary>
    Top,
    /// <summary>Center text vertically within the button's box.</summary>
    Center,
    /// <summary>Align text to the bottom edge of the button's box.</summary>
    Bottom,
}

/// <summary>Vertical alignment of a GUI component within its canvas.</summary>
public enum VerticalAlignment
{
    /// <summary>Align to the top edge of the canvas.</summary>
    Top,
    /// <summary>Center vertically within the canvas.</summary>
    Center,
    /// <summary>Align to the bottom edge of the canvas.</summary>
    Bottom,
    /// <summary>Stretch to fill the available vertical space in the canvas.</summary>
    Stretch,
}
