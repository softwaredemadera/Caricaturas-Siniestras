using UnityEngine;

public static class FilmEffectPalette
{
    // Paleta de colores vintage del proyecto
    public static readonly Color Cream = new (0.941f, 0.769f, 0.541f);    // #F0C48A
    public static readonly Color Beige = new (0.745f, 0.604f, 0.439f);    // #BE9A70
    public static readonly Color Brown = new (0.306f, 0.239f, 0.192f);    // #4E3D31
    public static readonly Color Dark = new (0.075f, 0.063f, 0.051f);     // #13100D
    public static readonly Color DeepBrown = new (0.216f, 0.161f, 0.125f); // #372920

    // Devuelve todos los colores de la paleta
    public static readonly Color[] All =
    {
        Cream,
        Beige,
        Brown,
        Dark,
        DeepBrown
    };

}