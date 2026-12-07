namespace Chess.Library.Entities;

public static class ColourTypeExtensions
{
    public static bool IsWhite(this ColourType colourType)
    {
        return colourType == ColourType.White;
    }
    
    public static ColourType ToOpposite(this ColourType colourType) => colourType.IsWhite() 
        ? ColourType.Black 
        : ColourType.White;
}